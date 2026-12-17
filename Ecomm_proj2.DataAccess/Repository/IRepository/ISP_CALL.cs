using System;
using Dapper;
using System.Collections.Generic;
using System.Text;

namespace Ecomm_proj2.DataAccess.Repository.IRepository
{
    public interface ISP_CALL : IDisposable
    {
        void Execute(string procedureName, DynamicParameters param = null);
        T Single<T>(string procedureName, DynamicParameters param = null);
        T OneRecord<T>(string procedureName, DynamicParameters param = null);
        IEnumerable<T> List<T>(string procedureName, DynamicParameters param = null);
        Tuple<IEnumerable<T1>, IEnumerable<T2>> List<T1, T2>(string procedureName,
            DynamicParameters param = null);
    }
}
