# TESTING - A "smoke test" starts the real app, with a real database, and uses it the way
# a browser would. A build only proves that the code compiles. This also proves that the
# database queries run and that the main protections work. It uses a throwaway database
# and fake keys, so run it only there. #LEARN-19
import hashlib, hmac, http.cookiejar, json, os, re, subprocess, sys, time
import urllib.error, urllib.parse, urllib.request
from concurrent.futures import ThreadPoolExecutor
from datetime import date, timedelta

BASE = os.environ["SMOKE_URL"]
SERVER, DATABASE = os.environ["SMOKE_SQL_SERVER"], os.environ["SMOKE_SQL_DATABASE"]
SECRET = os.environ["StripeKeys__WebhookSecret"]
EMAIL, PASSWORD = "smoke@example.com", "Smoke-Test-123!"
failures = []


class NoRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, *args):
        return None


opener = urllib.request.build_opener(urllib.request.HTTPCookieProcessor(http.cookiejar.CookieJar()), NoRedirect)


def call(path, form=None, body=None, headers=None):
    data = urllib.parse.urlencode(form).encode() if form is not None else body
    request = urllib.request.Request(BASE + path, data=data, headers=headers or {})
    try:
        response = opener.open(request, timeout=90)
    except urllib.error.HTTPError as error:
        response = error
    return response.status, response.headers.get("Location", ""), response.read().decode("utf-8", "replace")


def token(path):
    status, _, page = call(path)
    found = re.search(r'name="__RequestVerificationToken" type="hidden" value="([^"]+)"', page)
    if not found:
        sys.exit(f"No anti-forgery token on {path} (status {status})")
    return found.group(1)


def post(page, path, fields):
    return call(path, {**fields, "__RequestVerificationToken": token(page)})


def sql(query):
    result = subprocess.run(
        ["sqlcmd", "-S", SERVER, "-d", DATABASE, "-I", "-b", "-h", "-1", "-W", "-s", "|", "-Q", "SET NOCOUNT ON; " + query],
        capture_output=True, text=True)
    if result.returncode:
        sys.exit(f"SQL failed: {result.stdout} {result.stderr}")
    return [line.split("|") for line in result.stdout.splitlines() if line.strip()]


def check(name, ok, detail=""):
    print(("PASS " if ok else "FAIL ") + name + ("" if ok else f"  -> {detail}"), flush=True)
    if not ok:
        failures.append(name)


for _ in range(60):
    try:
        if call("/health")[0] == 200:
            break
    except OSError:
        pass
    time.sleep(2)

check("health endpoint answers", call("/health")[0] == 200)
check("home page loads from the database", call("/")[0] == 200)
check("unknown villa is 404", call("/Villa/Details/999999")[0] == 404)
check("unknown amenity is 404", call("/Amenity/Details/999999")[0] == 404)

check_in = (date.today() + timedelta(days=30)).isoformat()
status, _, page = post("/", "/Home/GetVillaListByDate", {"checkInDate": check_in, "nights": 3})
check("availability search runs on SQL Server", status == 200, status)
status, _, _ = post("/", "/Home/GetVillaListByDate", {"checkInDate": check_in, "nights": 2000000000})
check("huge number of nights is refused", status == 400, status)

register = {"RegisterReq.FullName": "Smoke Tester", "RegisterReq.Email": EMAIL,
            "RegisterReq.Password": PASSWORD, "RegisterReq.Phone": "0100000000", "RegisterReq.Role": "Admin"}
status, _, page = post("/Auth/Register", "/Auth/Register", register)
check("sign-up works while email is down", status == 200 and "Check your email" in page, status)
status, _, page = post("/Auth/Register", "/Auth/Register", register)
check("second sign-up looks the same", status == 200 and "Check your email" in page, status)
roles = sql(f"SELECT r.Name FROM AspNetUsers u JOIN AspNetUserRoles ur ON ur.UserId=u.Id "
            f"JOIN AspNetRoles r ON r.Id=ur.RoleId WHERE u.Email='{EMAIL}'")
check("posted Admin role is ignored", roles == [["Member"]], roles)

sql(f"UPDATE AspNetUsers SET EmailConfirmed=1 WHERE Email='{EMAIL}'")
status, location, _ = post("/Auth/Login", "/Auth/Login?returnUrl=https%3A%2F%2Fevil.example.com",
                           {"Email": EMAIL, "Password": PASSWORD})
check("sign-in doesn't redirect to another site", status == 302 and location == "/", (status, location))
user_id = sql(f"SELECT Id FROM AspNetUsers WHERE Email='{EMAIL}'")[0][0]
other_id = sql(f"SELECT TOP 1 Id FROM AspNetUsers WHERE Email<>'{EMAIL}'")[0][0]

villa_id = int(sql("SELECT TOP 1 Id FROM Villas ORDER BY Id")[0][0])
# The seed data has no villa numbers, so give the first villa two rooms.
for number in (9001, 9002):
    sql(f"IF NOT EXISTS (SELECT 1 FROM VillaNumbers WHERE VillaId={villa_id} AND VillaNo={number}) "
        "INSERT INTO VillaNumbers (VillaNo,VillaId,Id,IsAvailable,CreatedBy,CreatedDate) "
        f"VALUES ({number},{villa_id},0,1,'smoke',SYSUTCDATETIME())")
rooms = [int(row[0]) for row in sql(f"SELECT VillaNo FROM VillaNumbers WHERE VillaId={villa_id}")]
price = float(sql(f"SELECT PricePerNight FROM Villas WHERE Id={villa_id}")[0][0])
sql(f"DELETE FROM Bookings WHERE VillaId={villa_id}")

finalize = f"/Booking/FinalizeBooking?villaId={villa_id}&nights=3&checkInDate={check_in}"
booking_form = {"VillaId": villa_id, "CheckInDate": check_in, "Nights": 3, "Name": "Smoke Tester",
                "Email": EMAIL, "Phone": "0100000000", "TotalCost": 1, "Status": "Approved"}


def my_bookings():
    return sql(f"SELECT Status, CAST(TotalCost AS float), IsPaymentSuccessful FROM Bookings WHERE UserId='{user_id}' ORDER BY Id")


# The Stripe key is fake, so Stripe refuses and the app must give the room back.
status, location, _ = post(finalize, "/Booking/FinalizeBooking", booking_form)
check("booking survives a Stripe failure", status == 302 and "FinalizeBooking" in location, (status, location))
rows = my_bookings()
check("server sets price and status, then releases the room",
      len(rows) == 1 and rows[0][0] == "Cancelled" and float(rows[0][1]) == price * 3 and rows[0][2] == "0", rows)


def add_booking(owner, room, booked_at, session="NULL"):
    sql("INSERT INTO Bookings (UserId,VillaId,VillaNumber,Name,Email,Phone,CheckInDate,CheckOutDate,BookingDate,"
        "ActualCheckInDate,ActualCheckOutDate,IsPaymentSuccessful,PaymentDate,Nights,PricePerNight,TotalCost,Status,"
        "StripeSessionId,CreatedBy,CreatedDate) VALUES "
        f"('{owner}',{villa_id},{room},'x','x@example.com','1','{check_in}',DATEADD(day,3,'{check_in}'),{booked_at},"
        f"'0001-01-01','0001-01-01',0,'0001-01-01',3,{price},{price * 3},'Pending',{session},'smoke',SYSUTCDATETIME())")


for room in rooms:
    add_booking(other_id, room, "SYSUTCDATETIME()")
status, _, _ = post(finalize, "/Booking/FinalizeBooking", booking_form)
check("fresh unpaid holds block the villa", status == 302 and len(my_bookings()) == 1, my_bookings())

sql(f"UPDATE Bookings SET BookingDate=DATEADD(hour,-1,SYSUTCDATETIME()) WHERE UserId='{other_id}' AND VillaId={villa_id}")
post(finalize, "/Booking/FinalizeBooking", booking_form)
check("old unpaid holds don't block", len(my_bookings()) == 2, my_bookings())

# Many requests at the same moment: SQL Server may refuse some, but none may crash.
form = {**booking_form, "__RequestVerificationToken": token(finalize)}
with ThreadPoolExecutor(8) as pool:
    results = list(pool.map(lambda _: call("/Booking/FinalizeBooking", form)[0], range(8)))
check("simultaneous bookings never crash", all(code == 302 for code in results), results)


def webhook(event_type, session_id, payment_status, secret=SECRET):
    payload = json.dumps({
        "id": "evt_smoke", "object": "event", "api_version": "2025-01-27.acacia", "created": int(time.time()),
        "livemode": False, "pending_webhooks": 1, "request": {"id": None, "idempotency_key": None},
        "type": event_type,
        "data": {"object": {"id": session_id, "object": "checkout.session",
                            "payment_status": payment_status, "payment_intent": "pi_smoke"}}})
    stamp = int(time.time())
    signature = hmac.new(secret.encode(), f"{stamp}.{payload}".encode(), hashlib.sha256).hexdigest()
    return call("/stripe/webhook", body=payload.encode(),
                headers={"Content-Type": "application/json", "Stripe-Signature": f"t={stamp},v1={signature}"})[0]


def by_session(session_id):
    return sql(f"SELECT Status, IsPaymentSuccessful, CONVERT(varchar(33), PaymentDate, 126) FROM Bookings WHERE StripeSessionId='{session_id}'")[0]


add_booking(user_id, rooms[0], "SYSUTCDATETIME()", "'cs_smoke_paid'")
check("webhook with a wrong signature is rejected",
      webhook("checkout.session.completed", "cs_smoke_paid", "paid", "whsec_wrong") == 400
      and by_session("cs_smoke_paid")[0] == "Pending")
check("webhook without a signature is rejected", call("/stripe/webhook", body=b"{}")[0] == 400)
status = webhook("checkout.session.completed", "cs_smoke_paid", "paid")
paid = by_session("cs_smoke_paid")
check("signed webhook confirms the booking", status == 200 and paid[:2] == ["Approved", "1"], (status, paid))
status = webhook("checkout.session.completed", "cs_smoke_paid", "paid")
check("repeated webhook changes nothing", status == 200 and by_session("cs_smoke_paid") == paid, by_session("cs_smoke_paid"))

add_booking(user_id, rooms[0], "SYSUTCDATETIME()", "'cs_smoke_expired'")
status = webhook("checkout.session.expired", "cs_smoke_expired", "unpaid")
check("expired checkout releases the room", status == 200 and by_session("cs_smoke_expired")[0] == "Cancelled", status)

add_booking(user_id, rooms[0], "SYSUTCDATETIME()", "'cs_smoke_race'")
with ThreadPoolExecutor(6) as pool:
    results = list(pool.map(lambda _: webhook("checkout.session.completed", "cs_smoke_race", "paid"), range(6)))
status = webhook("checkout.session.completed", "cs_smoke_race", "paid")  # Stripe's later retry
check("the same payment arriving at once is safe",
      all(code in (200, 503) for code in results) and status == 200 and by_session("cs_smoke_race")[:2] == ["Approved", "1"],
      (results, status, by_session("cs_smoke_race")))

# Make the test user an admin, then sign in again to get the new role.
sql(f"INSERT INTO AspNetUserRoles (UserId,RoleId) SELECT '{user_id}', Id FROM AspNetRoles WHERE Name='Admin'")
post("/Auth/Login", "/Auth/Login", {"Email": EMAIL, "Password": PASSWORD})
booking_id, room = sql("SELECT Id, VillaNumber FROM Bookings WHERE StripeSessionId='cs_smoke_race'")[0]


def admin_action(action, fields):
    status = post(finalize, f"/Booking/{action}", {"id": booking_id, **fields})[0]
    return status, by_session("cs_smoke_race")[0]


check("booking page loads for an admin", call(f"/Booking/Details/{booking_id}")[0] == 200)
result = admin_action("CheckOut", {})
check("a booking can't be checked out before check-in", result == (302, "Approved"), result)
result = admin_action("CheckIn", {"villaNumber": room})
check("admin check-in is saved", result == (302, "CheckedIn"), result)
result = admin_action("Cancel", {})
check("a checked-in booking can't be cancelled", result == (302, "CheckedIn"), result)
result = admin_action("CheckOut", {})
check("admin check-out is saved", result == (302, "Completed"), result)

add_booking(user_id, rooms[0], "SYSUTCDATETIME()")
booking_id = sql("SELECT MAX(Id) FROM Bookings")[0][0]
post(finalize, "/Booking/Cancel", {"id": booking_id})
status_now = sql(f"SELECT Status FROM Bookings WHERE Id={booking_id}")[0][0]
check("admin cancel is saved", status_now == "Cancelled", status_now)

codes = [post("/Auth/VerifyEmail", "/Auth/VerifyEmail", {"Email": "nobody@example.com"})[0] for _ in range(12)]
check("sign-in forms are rate limited", 429 in codes, codes)

print(f"\n{len(failures)} failure(s)")
sys.exit(1 if failures else 0)
