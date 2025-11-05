using System.ComponentModel.DataAnnotations;

namespace ProductGrpc.Model
{
    public class Brand
    {
        [Key]
        public int BrandId { get; set; }
        public string BrandName { get; set; }
        public virtual IEnumerable<Product> Products { get; set; }
    }
}
