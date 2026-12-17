using Ecomm_proj2.DataAccess.Data;
using Ecomm_proj2.DataAccess.Repository.IRepository;
using Ecomm_proj2.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Ecomm_proj2.DataAccess.Repository
{
    public class CategoryRepository : Repository<Category>, ICategoryRepository
    {
        private readonly ApplicationDbContext _context;
        public CategoryRepository(ApplicationDbContext context) : base(context)
        {
            _context = context;
        }
    }
}
