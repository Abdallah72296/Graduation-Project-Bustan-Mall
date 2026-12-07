using Newtonsoft.Json;
using System.ComponentModel.DataAnnotations.Schema;

namespace E_come.Model
{
    public class Order
    {

        public int Id { get; set; }
        public List<Product> Products { get; set; } = new List<Product>();

        public string QuantitiesJson { get; set; }

        [NotMapped]
        public Dictionary<int, int> Quantities
        {
            get => QuantitiesJson == null ? new Dictionary<int, int>() : JsonConvert.DeserializeObject<Dictionary<int, int>>(QuantitiesJson);
            set => QuantitiesJson = JsonConvert.SerializeObject(value);
        }
        public DateTime Date { get; set; }
        public string Status { get; set; }

        public string? SessionId { get; set; }

        [ForeignKey("User")]
        public string UserId { get; set; }
        public ApplicationUser User { get; set; }
        public decimal Price { get; set; }
        public string OrderNumber { get; set; }
        public bool IsDelivered => DateTime.Now >= Date.AddDays(9);
    }
}
