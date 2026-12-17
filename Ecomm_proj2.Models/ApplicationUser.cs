using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace Ecomm_proj2.Models
{
    public class ApplicationUser : IdentityUser
    {
            [Required]
            public string Name { get; set; }

            [DisplayName("Street Address")]
            public string StreetAddress { get; set; }

            public string City { get; set; }

            public string State { get; set; }

            [DisplayName("Postal Code")]
            public string PostalCode { get; set; }

            [DisplayName("Company")]
            public int? CompanyId { get; set; }

            [ForeignKey("CompanyId")]
            public Company Company { get; set; }

            [NotMapped]
            public string Role { get; set; }
    }
}
