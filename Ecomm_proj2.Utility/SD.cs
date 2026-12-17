using System;
using System.Collections.Generic;
using System.Text;

namespace Ecomm_proj2.Utility
{
    public static class SD
    {
        // SP Cover Type
        public const string SP_GetCoverTypes = "SP_GetCoverTypes";
        public const string SP_GetCoverType = "SP_GetCoverType";
        public const string SP_CreateCoverTypes = "SP_CreateCoverType";
        public const string SP_UpdateCoverTypes = "SP_UpdateCoverType";
        public const string SP_DeleteCoverTypes = "SP_DeleteCoverType";


        //Roles
        public const string Role_Admin = "Admin User";
        public const string Role_Employee = "Employee User";
        public const string Role_Company = "Company User";
        public const string Role_Individual = "Individual User";

        //Session Cart Count
        public const string Ss_CartSessionCount = "Cart Count Session";

        public static double GetPriceBasedOnQuantity(double quantity, double price, double price50, double price100)
        {
            if (quantity < 50)
                return price;
            else if (quantity < 100)
                return price50; return price100;
        }

        //Order Status
        public const string OrderStatusPending = "Pending";
        public const string OrderStatusApproved = "Approved";
        public const string OrderStatusInProgress = "Processing";
        public const string OrderStatusShipped = "Shipped";
        public const string OrderStatusCancelled = "Cancelled";
        public const string OrderStatusRefunded = "Refunded";

        //Payment Status
        public const string PaymentStatusPending = "Pending";
        public const string PaymentStatusApproved = "Approved";
        public const string PaymentStatusDelayPayment = "PaymentStatusDelayed";
        public const string PaymentStatusRejected = "Rejected";

    }
}
