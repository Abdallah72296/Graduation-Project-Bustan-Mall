using E_come.Model;
using Stripe.Checkout;

namespace E_come.services.IRepository
{
    public interface IpaymentService
    { 
        Task<string> CreateCheckoutSession(string userId);
    }
}
