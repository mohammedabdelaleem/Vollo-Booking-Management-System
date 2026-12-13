using Mapster;
using Microsoft.EntityFrameworkCore.Query;

namespace Vollo.Infrastructure.Repository;

public class GenericRepository<T> : IGenericRepository<T> where T : BaseEntity // we need id at save
{
	private readonly AppDbContext context;
	private DbSet<T> dbSet;
	public GenericRepository(AppDbContext context)
	{
		this.context = context;
		dbSet = context.Set<T>();
	}


	public async Task<List<T>> GetAllAsync(
		Expression<Func<T, bool>>? predicate = null,
		//string? include = null,
		Func<IQueryable<T>, IIncludableQueryable<T, object>>? include = null,
		int? size = null,
		int? skip = null,
        bool isTracked = false,
        CancellationToken cancellationToken = default)
	{
		IQueryable<T> query = dbSet.AsQueryable();

	if (!isTracked)
	{
	  query = query.AsNoTracking();
	}

		// Filtering
		if (predicate != null)
		{
			query = query.Where(predicate);
		}

		// Includes (string-based)
		//if (!string.IsNullOrWhiteSpace(include))
		//{
		//	foreach (var entity in include.Split(",", StringSplitOptions.RemoveEmptyEntries))
		//	{
		//		query = query.Include(entity.Trim());
		//	}
		//}

		if (include != null)
		{
			query = include(query);
		}

		// Paging (skip + take)
		if (skip.HasValue)
		{
			query = query.Skip(skip.Value);
		}

		if (size.HasValue)
		{
			query = query.Take(size.Value);
		}

		return await query.ToListAsync(cancellationToken);
	}

	public async Task<IEnumerable<SimpleEntity>> GetAllInShortAsync(
	Expression<Func<T, bool>>? predicate = null,
	//string? include = null,
	Func<IQueryable<T>, IIncludableQueryable<T, object>>? include = null,
	int? size = null,
	int? skip = null,
    bool isTracked = false,
    CancellationToken cancellationToken = default)
	{
		IQueryable<T> query = dbSet.AsQueryable();

    if (!isTracked)
    {
      query = query.AsNoTracking();
    }
    
	// Filtering
    if (predicate != null)
		{
			query = query.Where(predicate);
		}

		

		if (include != null)
		{
			query = include(query);
		}

		// Paging (skip + take)
		if (skip.HasValue)
		{
			query = query.Skip(skip.Value);
		}

		if (size.HasValue)
		{
			query = query.Take(size.Value);
		}

		return await query.
			ProjectToType<SimpleEntity>()
			.ToListAsync(cancellationToken);
	}


	public async Task<T?> GetAsync(Expression<Func<T, bool>>? predicate = null,
//string? include = null,
Func<IQueryable<T>, IIncludableQueryable<T, object>>? include = null,
bool isTracked = false,
        CancellationToken cancellationToken = default)
	{
		IQueryable<T> query = dbSet.AsQueryable();

    if (!isTracked)
    {
      query = query.AsNoTracking();
    }

    if (predicate != null)
		{
			query = query.Where(predicate);
		}

		//if (include != null && !string.IsNullOrWhiteSpace(include))
		//{
		//	foreach (var entity in include.Split(","))
		//	{
		//		query = query.Include(entity);
		//	}
		//}

		if (include != null)
		{
			query = include(query);
		}

		return await query.SingleOrDefaultAsync(cancellationToken);
	}

	public async Task SaveAsync(T entity, string username, CancellationToken cancellationToken = default)
	{
		if (entity.Id == 0) // so wee need to ensure T is inherited from BaseEntity
		{
			entity.CreatedDate = DateTime.UtcNow;
			entity.CreatedBy = username;
			await dbSet.AddAsync(entity, cancellationToken);
		}
		else
		{
			var entityDb = await dbSet.FirstOrDefaultAsync(x => x.Id == entity.Id, cancellationToken);

			if (entityDb is null)
				throw new InvalidOperationException($"Entity with Id {entity.Id} not found.");
				

			// BUG - Adapt copies EVERY property, including the ones the edit form never sends.
			// So each edit replaced "created by" and "created on" with empty defaults.
			// Keep the original values. #LEARN-18
			var createdBy = entityDb.CreatedBy;
			var createdDate = entityDb.CreatedDate;

			entity.Adapt(entityDb);

			entityDb.CreatedBy = createdBy;
			entityDb.CreatedDate = createdDate;

			entityDb.UpdatedDate = DateTime.UtcNow;
			entityDb.UpdatedBy = username;

			//dbSet.Update(entityDb);
		}
	}




	public bool Remove(T entity)
	{

		dbSet.Remove(entity);
		return true;
	}

	public bool RemoveRange(IEnumerable<T> entities)
	{
		dbSet.RemoveRange(entities);
		return true;
	}
	public Task<bool> IsExistsAsync(
		Expression<Func<T, bool>> predicate,
		CancellationToken cancellationToken = default)
	{
		if (predicate is null)
			throw new ArgumentNullException(nameof(predicate), "Predicate cannot be null.");

		return dbSet.AnyAsync(predicate, cancellationToken);
	}

    public Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null, CancellationToken cancellationToken = default)
    {
	return dbSet.CountAsync(predicate, cancellationToken);
    }
}
