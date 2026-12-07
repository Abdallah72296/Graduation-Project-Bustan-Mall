namespace E_come.DTO.OrderDTO
{
    public class ProductOrderDTO
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public double Price { get; set; }
        public int Quantity { get; set; }

        public IEnumerable<string> image { get; set; }

    }
}
