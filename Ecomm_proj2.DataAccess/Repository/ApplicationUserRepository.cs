using Ecomm_proj2.DataAccess.Data;
using Ecomm_proj2.DataAccess.Repository.IRepository;
using Ecomm_proj2.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Ecomm_proj2.DataAccess.Repository
{
    internal class ApplicationUserRepository : Repository<ApplicationUser> , IApplicationUserRepository
    {
        private readonly ApplicationDbContext _context;
        public ApplicationUserRepository(ApplicationDbContext context) : base(context)
        {
            _context = context;
        }
    }
}
