using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq.Expressions;
using System.Text;

namespace Ecomm_proj2.DataAccess.Repository.IRepository
{
    public interface IRepository<T> where T : class
    {
        void Add(T entity);
        void Update (T entity);
        T Get(int id);
        void Remove (int id);
        void Remove(T entity);
        void RemoveRanges(IEnumerable<T> values);
        IEnumerable<T> GetAll(Expression<Func<T, bool>> filter = null,
            Func<IQueryable<T>, IOrderedQueryable<T>> orderBy = null,
            string includeProperties = null);

        T FirstOrDefault(Expression<Func<T, bool>> filter = null,
            String includeProperties = null);
    }
}
