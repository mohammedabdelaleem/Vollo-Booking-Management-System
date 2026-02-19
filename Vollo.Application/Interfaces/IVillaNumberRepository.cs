

namespace Vollo.Application.Interfaces;

public interface IVillaNumberRepository : IGenericRepository<VillaNumber>
{
	Task SaveAsyncV2(VillaNumber entity, bool exists, string username, CancellationToken cancellationToken = default);
}
