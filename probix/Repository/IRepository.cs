using System.Linq.Expressions;
using System.Threading.Tasks;

namespace ProBix.Repository
{
    public interface IRepository<T> where T : class
    {
        Task<IEnumerable<T>> GetAsync();
        Task<T?> GetByIdAsync(int id);
        Task<IEnumerable<T>> FindAsync(Expression<Func<T, bool>> predicate);
        Task<T> FindOneAsync(Expression<Func<T, bool>> predicate);
        Task<T> AddAsync(T entity);
        Task<T> Add(T entity);
        Task SaveChangesAsync();
        Task<IEnumerable<T>> AddManyAsync(IEnumerable<T> entities);
        Task<T> UpdateAsync(T entity);
        Task<bool> UpdatePartialAsync<E, TDto>(E entity, TDto dto) where E : class where TDto : class;
        Task DeleteAsync(T entity);
        Task DeleteManyAsync(IEnumerable<T> entities);
        Task ExecuteInTransactionAsync(Func<Task> action);
        Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> action);
        Task<T> TransactionAsync<T>(Func<Task<T>> action);
        Task ExecuteRawQueryAsync(string query);
    }
}
