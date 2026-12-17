using Ecomm_proj2.DataAccess.Data;
using Ecomm_proj2.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Ecomm_proj2.DataAccess.Repository.IRepository
{
    public class OrderDetailRepository : Repository<OrderDetail>, IOrderDetailRepository
    {
        private readonly ApplicationDbContext _context;
        public OrderDetailRepository(ApplicationDbContext context) : base(context)
        {
            _context = context;
        }
    }
}
