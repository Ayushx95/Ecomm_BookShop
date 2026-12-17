using System;
using System.Collections.Generic;
using System.Text;

namespace Ecomm_proj2.Models.Models
{
    public class ShoppingCartVM
    {
        public IEnumerable<ShoppingCart> ListCart { get; set; }
        public OrderHeader OrderHeader { get; set; }
    }
}
