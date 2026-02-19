
using System.Linq.Expressions;

namespace Vollo.Application.Interfaces;

public interface IVillaRepository : IGenericRepository<Villa>
{
	//Task<IEnumerable<Villa>> GetAllAsync(Expression<Func<Villa, bool>>? predicate=null, string? includeProperties=null, CancellationToken cancellationToken=default);
	//Task<Villa> GetAsync(Expression<Func<Villa, bool>> predicate , string? includeProperties = null, CancellationToken cancellationToken = default);
	//Task SaveAsync(Villa villa,string username, CancellationToken cancellationToken = default);
	//Task SaveChangesAsync(CancellationToken cancellationToken = default);
	//Task DeleteAsync(int id, CancellationToken cancellationToken = default);
	//bool Delete(Villa villa);


	Task<string> GetImageFileAsync(int itemId, CancellationToken cancellationToken);


}
