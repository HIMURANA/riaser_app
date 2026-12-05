using AutoMapper;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using System.Collections.Generic;
using System.Linq.Expressions;

namespace ProBix.Repository
{
    public class Repository<T> : IRepository<T> where T : class
    {
        protected readonly DbSet<T> _dbSet;
        private readonly Data.AppDbContext _dbContext;

        private readonly IMapper _mapper;

        public Repository(Data.AppDbContext dbContext, IMapper mapper)
        {
            _dbSet = dbContext.Set<T>();
            _dbContext = dbContext;
            _mapper = mapper;
        }

        public async Task<IEnumerable<T>> GetAsync()
        {
            return await _dbSet.ToListAsync();
        }

        public async Task<T?> GetByIdAsync(int id)
        {
            return await _dbSet.FindAsync(id);
        }

        public async Task<IEnumerable<T>> FindAsync(Expression<Func<T, bool>> predicate)
        {
            return await _dbSet.Where(predicate).ToListAsync();
        }

        public async Task<T?> FindOneAsync(Expression<Func<T, bool>> predicate)
        {
            return await _dbSet.SingleOrDefaultAsync(predicate);
        }

        public async Task<T> AddAsync(T entity)
        {
            await _dbSet.AddAsync(entity);
            await _dbContext.SaveChangesAsync();
            return entity;
        }

        public async Task<T> Add(T entity)
        {
            await _dbSet.AddAsync(entity);
            return entity;
        }

        public async Task SaveChangesAsync()
        {
            await _dbContext.SaveChangesAsync();
        }

        public async Task<IEnumerable<T>> AddManyAsync(IEnumerable<T> entities)
        {
            await _dbSet.AddRangeAsync(entities);
            await _dbContext.SaveChangesAsync();
            return entities;
        }

        public async Task<T> UpdateAsync(T entity)
        {
            _dbContext.Update(entity);
            await _dbContext.SaveChangesAsync();
            return entity;
        }

        public async Task<bool> UpdatePartialAsync<E, TDto>(E entity, TDto dto) where E : class where TDto : class
        {
            if (entity == null) throw new ArgumentNullException(nameof(entity));
            if (dto == null) throw new ArgumentNullException(nameof(dto));

            var entityEntry = _dbContext.Entry(entity);
            var dtoType = typeof(TDto);
            var entityType = typeof(E);

            foreach (var dtoProp in dtoType.GetProperties())
            {
                var newValue = dtoProp.GetValue(dto);
                if (newValue == null)
                    continue; // Null means "don't update"

                var entityProp = entityType.GetProperty(dtoProp.Name);
                if (entityProp == null || !entityProp.CanWrite)
                    continue;

                var propertyEntry = entityEntry.Property(entityProp.Name);

                // 🛑 Skip primary keys
                if (propertyEntry.Metadata.IsPrimaryKey())
                    continue;

                // 🛑 Skip identifying foreign keys
                if (propertyEntry.Metadata.IsForeignKey() && propertyEntry.Metadata.IsKey())
                    continue;

                // ✅ Apply new value
                entityProp.SetValue(entity, newValue);
                propertyEntry.IsModified = true;
            }

            await _dbContext.SaveChangesAsync();
            return true;
        }

        public async Task DeleteAsync(T entity)
        {
            _dbSet.Remove(entity);
            await _dbContext.SaveChangesAsync();
        }

        public async Task DeleteManyAsync(IEnumerable<T> entities)
        {
            _dbSet.RemoveRange(entities);
            await _dbContext.SaveChangesAsync();
        }

        public async Task ExecuteInTransactionAsync(Func<Task> action)
        {
            using var transaction = await _dbContext.Database.BeginTransactionAsync();
            try
            {
                await action();
                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> action)
        {
            using var transaction = await _dbContext.Database.BeginTransactionAsync();
            try
            {
                var result = await action();
                await transaction.CommitAsync();
                return result;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<T> TransactionAsync<T>(Func<Task<T>> action)
        {
            using var transaction = await _dbContext.Database.BeginTransactionAsync();
            try
            {
                var result = await action();

                await _dbContext.SaveChangesAsync(); // ✅ ONLY ONCE
                await transaction.CommitAsync();

                return result;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task ExecuteRawQueryAsync(string query)
        {
            if (string.IsNullOrWhiteSpace(query))
                throw new ArgumentException("Query cannot be null or empty.", nameof(query));

            try
            {
                using var transaction = await _dbContext.Database.BeginTransactionAsync();

                try
                {
                    await _dbContext.Database.ExecuteSqlRawAsync(query);
                    await transaction.CommitAsync();
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();

                    Console.WriteLine($"An error occurred during query execution: {ex.Message}");
                    throw new ArgumentException(ex.Message, nameof(query), ex.InnerException);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"An unexpected error occurred: {ex.Message}");
                throw new ArgumentException(ex.Message, nameof(query), ex.InnerException); ;
            }
        }
    }
}

