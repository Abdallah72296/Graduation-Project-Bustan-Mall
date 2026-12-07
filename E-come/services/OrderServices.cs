using E_come.DTO.OrderDTO;
using E_come.Model;
using E_come.services.Business;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using Stripe.Checkout;
using System.Text;

namespace E_come.services
{
    public class OrderServices : IOrderRepository
    {
        private readonly DBContext context;
        private readonly UserManager<ApplicationUser> userManager;
        private readonly IEmailSender emailSender;
        private readonly ILogger<OrderServices> logger;
        private readonly IHttpContextAccessor httpContextAccessor;
        private readonly ICartReposatory cartReposatory;

        public OrderServices(DBContext context, UserManager<ApplicationUser> userManager, IEmailSender emailSender, ILogger<OrderServices> logger, IHttpContextAccessor httpContextAccessor, ICartReposatory cartReposatory)
        {
            this.context = context;
            this.userManager = userManager;
            this.emailSender = emailSender;
            this.logger = logger;
            this.httpContextAccessor = httpContextAccessor;
            this.cartReposatory = cartReposatory;
        }

        public async Task<string> CancelOrder(string userId, string orderN)
        {
            var user = await userManager.FindByIdAsync(userId);
            var orderDB = await context.Orders.Include(o => o.Products).FirstOrDefaultAsync(o => o.OrderNumber == orderN && o.User.Id == userId);
            if (orderDB == null)
                return "The order number is inavlid";
            if (DateTime.Now >= orderDB.Date.AddDays(3))
                return "Sorry you cannot cancel the order after 3 days";
            /* int indx = 0;
             foreach (var item in orderDB.Quantities)
             {
                 orderDB.Products[indx].quantity += item;
                 if (orderDB.Products[indx].UserId != null)
                 {
                     var seller = await userManager.FindByIdAsync(orderDB.Products[indx].UserId);
                     await emailSender.SendEmailAsync(seller.Email, "E-Commerce", $"The user ( {user.UserName} ) has Cancelled the order of a {orderDB.Products[indx].quantity} of your product ( {orderDB.Products[indx].Item_Name} ) ");

                 }
                 indx++;
             }*/

            foreach (var product in orderDB.Products)
            {
                if (orderDB.Quantities.TryGetValue(product.Id, out int quantity))
                {
                    product.quantity += quantity;


                    if (product.UserId != null)
                    {
                        var seller = await userManager.FindByIdAsync(product.UserId);
                        await emailSender.SendEmailAsync(seller.Email, "E-Commerce", $"The user ({user.UserName}) has cancelled the order of {quantity} of your product ({product.Item_Name}).");
                    }
                }
            }
            await context.SaveChangesAsync();
            context.Orders.Remove(orderDB);
            context.SaveChanges();
            await emailSender.SendEmailAsync(user.Email, "Bustan Mall", $"You have cancelled Order with number{orderN}");
            return "Order Cancelled Successfully";

        }

        /* public async Task<string> CheckOut(string userId)
         {
             var user =await userManager.Users.Include(u => u.MyOrders).Include(u => u.MyCart).SingleAsync(u => u.Id == userId);
             var userProducts = await context.userCarts.Where(c => c.User.Id == userId).Include(c => c.Product).ToListAsync();
             if (userProducts.Count == 0)
                 return "You have no item in your cart";
             double Payment = 0;
             var productsDb = new List<Product>();
             var quantities = new List<KeyValuePair<int, int>>();
             var sortedQuantities = new List<int>();
             foreach (var item in userProducts)
             {
                 if (item.Product.quantity < item.Qunatity)
                     return $"Sorry This Qunatity of {item.Product.Item_Name} is Not Available";
                 Payment = Payment + item.Product.price * item.Qunatity;
                 item.Product.quantity -= item.Qunatity;


                 productsDb.Add(item.Product);
                 //if (item.Product.UserId != null)
                 //{
                 //    var seller = await userManager.FindByIdAsync(item.Product.UserId);
                 //    await emailSender.SendEmailAsync(seller.Email, "E-Commerce", $"The user ( {user.UserName} ) has bought a {item.Qunatity} of your product ( {item.Product.Item_Name} ) ");
                 //}
                 quantities.Add(new KeyValuePair<int, int>(item.Product.Id, item.Qunatity));
                 context.SaveChanges();
             }
             quantities = quantities.OrderBy(o => o.Key).ToList();
             foreach (var item in quantities)
             {
                 sortedQuantities.Add(item.Value);
             }
             var orderNumber = Guid.NewGuid().ToString();
             user.MyOrders.Add(new Order
             {
                 Date = DateTime.Now,
                 Products = productsDb,
                 Price = Payment,
                 Quantities = sortedQuantities,
                 OrderNumber = orderNumber,
                 Status = "Pending"

             }); 
            user.MyCart.Clear();
            context.SaveChanges();
             await emailSender.SendEmailAsync(user.Email, "Amazon", $"You Made Order with number ( {orderNumber} ) and total payment={Payment}  تم إتمامه بنجاح   .: https://amzneg.com/d/aRyt2Y8 ");
             return $"Total Payment is {Payment} ";
         } */

        public async Task<string> CheckOut(string userId)
        {
            var user = await userManager.Users
                                        .Include(u => u.MyOrders)
                                        .Include(u => u.MyCart)
                                        .SingleAsync(u => u.Id == userId);

            var userProducts = await context.userCarts
                                            .Where(c => c.User.Id == userId)
                                            .Include(c => c.Product)
                                            .ToListAsync();

            if (userProducts.Count == 0)
                return "You have no items in your cart";

            double payment = 0;
            var productsDb = new List<Product>();
            var quantities = new Dictionary<int, int>();

            foreach (var item in userProducts)
            {
                if (item.Product.quantity < item.Qunatity)
                    return $"Sorry, this quantity of {item.Product.Item_Name} is not available";

                payment += item.Product.price * item.Qunatity;
                item.Product.quantity -= item.Qunatity;

                productsDb.Add(item.Product);
                quantities[item.Product.Id] = item.Qunatity;
            }

            var orderNumber = Guid.NewGuid().ToString();
            var orderDate = DateTime.Now;
            var shippingDate = orderDate.AddHours(48);

            user.MyOrders.Add(new Order
            {
                Date = orderDate,
                Products = productsDb,
                Price = (decimal)payment,
                Quantities = quantities,
                OrderNumber = orderNumber,
                Status = "Pending"
            });

            context.userCarts.RemoveRange(user.MyCart);

            await context.SaveChangesAsync();

            // Prepare email content
            StringBuilder productsText = new StringBuilder();
            foreach (var item in userProducts)
            {
                productsText.AppendLine($"- {item.Product.Item_Name} ({item.Qunatity})");
            }
            string emailBody = $@"
                 <div style=""text-align:center;"">
                 <p>You made an order with number {orderNumber} and total payment = {payment}.</p>
                 <p> {productsText} </p>
                 <p>Your order will be shipped on {shippingDate}.</p>
                 <p>تم إتمام الطلب بنجاح!</p>";
            await emailSender.SendEmailAsync(user.Email, "Bustan Mall", emailBody);

            // Payment with Stripe integration
            //  string stripePaymentResult = await CreateCheckoutSession(payment, userId);

            return $"Total payment is {payment}"; //. Stripe Payment Result: {stripePaymentResult}";
        }


        private async Task<string> CreateCheckoutSession(double amount, string userId)
        {
            var userid = userId; // replace with actual user id retrieval logic
            var productsInCart = await cartReposatory.ViewCard(userId);
            var itemCount = productsInCart.Count();
            var httpContext = httpContextAccessor.HttpContext;

            var successUrl = $"{httpContext.Request.Scheme}://{httpContext.Request.Host}/api/payments/success";
            var cancelUrl = $"{httpContext.Request.Scheme}://{httpContext.Request.Host}/api/payments/cancel";

            var options = new SessionCreateOptions
            {
                LineItems = productsInCart.Select(product => new SessionLineItemOptions
                {
                    PriceData = new SessionLineItemPriceDataOptions
                    {
                        UnitAmount = (long)(product.ProductPrice * 100), // convert product price to cents
                        Currency = "usd",
                        ProductData = new SessionLineItemPriceDataProductDataOptions
                        {
                            Name = product.ProductName,
                        },
                    },
                    Quantity = product.Quantity,
                }).ToList(),

                Mode = "payment",
                SuccessUrl = successUrl,
                CancelUrl = cancelUrl,
            };

            var service = new SessionService();
            var session = await service.CreateAsync(options);

            return session.Id;
        }

        public Task<string> TrackOrder(string userId, string orderN)
        {
            throw new NotImplementedException();
        }

        /*public async Task<List<OrderDTO>> ViewOrders(string userId)
        {
            //   var ordersDB = await context.Orders.Include(o => o.Products).Where(o => o.User.Id == userId).ToListAsync();
             //var userProducts = await context.userCarts.Where(c => c.User.Id == userId).Include(c => c.Product).ToListAsync();
            var user = await userManager.Users.Include(u => u.MyOrders).ThenInclude(o => o.Products).SingleAsync(u => u.Id == userId);
            List<OrderDTO> userOrders = new List<OrderDTO>();//return
            foreach (var item in user.MyOrders)
            {
                int indx = 0;
                List<ProductOrderDTO> productsView = new List<ProductOrderDTO>();
                foreach (var product in item.Products)
                {
                    productsView.Add(new ProductOrderDTO
                    {
                        Description = product.Description,
                        Name = product.Item_Name,
                        Price = product.price,
                        Quantity = product.quantity.ToString()[indx],
                    });
                    indx++;
                   
                }
                userOrders.Add(new OrderDTO
                {
                    OerderDate = item.Date,
                    ProductStatus = item.Status,
                    OerderPrice = item.Price,
                    Products = productsView,
                    OrderNumber = item.OrderNumber

                });
            }
            return userOrders;
        }*/

        public async Task<List<OrderDTO>> ViewOrders(string userId)
        {
            try
            {
                logger.LogInformation("Started fetching orders for user {UserId}", userId);

                var user = await context.Users
                    .Include(u => u.MyOrders)
                    .ThenInclude(o => o.Products)
                    .SingleOrDefaultAsync(u => u.Id == userId);

                if (user == null)
                {
                    logger.LogWarning("User with ID {UserId} not found.", userId);
                    return null;
                }
                var httpContext = httpContextAccessor.HttpContext;
                var userOrders = user.MyOrders.Select(item => new OrderDTO
                {
                    OerderDate = item.Date,
                    ProductStatus = item.Status,
                    OerderPrice = (double)item.Price,

                    Products = item.Products.Select(product => new ProductOrderDTO
                    {
                        Id = product.Id,
                        Description = product.Description,
                        Name = product.Item_Name,
                        Price = product.price,
                        Quantity = product.quantity,
                        image = context.Images
                                .Where(pi => pi.ProductId == product.Id)
                                .Select(pi => $"{httpContext.Request.Scheme}://{httpContext.Request.Host}/images/{pi.ImagePath}")
                                .ToList(),

                    }).ToList(),
                    OrderNumber = item.OrderNumber
                }).ToList();

                logger.LogInformation("Successfully fetched orders for user {UserId}", userId);
                return userOrders;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "An error occurred while fetching orders for user {UserId}", userId);
                throw new ApplicationException($"An error occurred while fetching orders for user {userId}.", ex);
            }
        }

        private int GetQuantityForProduct(string quantitiesJson, int productId)
        {
            if (string.IsNullOrEmpty(quantitiesJson))
            {
                return 0;
            }

            var quantities = JsonConvert.DeserializeObject<Dictionary<int, int>>(quantitiesJson);
            return quantities.ContainsKey(productId) ? quantities[productId] : 0;
        }

    }

}

