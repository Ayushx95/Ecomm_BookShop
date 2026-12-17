using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace Ecomm_proj2.Models
{
    public class Category
    {
        public int Id { get; set; }
        [Required]

        public string Name { get; set; }
    }
}
