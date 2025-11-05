using Azure.Core;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using Microsoft.EntityFrameworkCore;
using PGrpc;
using ProductGrpc.Model;
using ProductGrpc.MyDbContext;
namespace ProductGrpc.Service
{
    public class ProductRepository : ProductService.ProductServiceBase
    {
        private readonly AppDbContext _context;

        public ProductRepository(AppDbContext context)
        {
            _context = context;
        }

        public async override Task<ProductResponse> AddProduct(CreateProductRequest request, ServerCallContext context)
        {

            if (request == null)
                throw new ArgumentNullException(nameof(request));

            var brand = await _context.Brands.FirstOrDefaultAsync(b => b.BrandName == request.BrandName);
            if (brand == null)
            {
                brand = new Brand { BrandName = request.BrandName };
                _context.Brands.Add(brand);
                await _context.SaveChangesAsync();
            }

            var category = await _context.Categories.FirstOrDefaultAsync(c => c.CategoryName == request.CategoryName);
            if (category == null)
            {
                category = new Category { CategoryName = request.CategoryName };
                _context.Categories.Add(category);
                await _context.SaveChangesAsync();
            }


            var product = new Product
            {
                ProductName = request.ProductName,
                Description = request.Description,
                Price = Convert.ToDecimal(request.Price),
                CategoryId = category.CategoryId,
                BrandId = brand.BrandId
            };

            _context.Products.Add(product);
            _context.SaveChanges();

            return new ProductResponse
            {
                ProductId = product.Id,
                ProductName = product.ProductName,
                Description = product.Description,
                Price = Convert.ToDouble(product.Price),
                CategoryName = category.CategoryName,
                BrandName = brand.BrandName
            };
        }

        public override async Task<ProductResponse> GetProduct(GetProductRequest request, ServerCallContext context)
        {
            var product = await _context.Products
                .Include(p => p.Brand)
                .Include(p => p.Category)
                .FirstOrDefaultAsync(p => p.Id == request.ProductId);
            if (product == null)
            {
                throw new RpcException(new Status(StatusCode.NotFound, $"Product with ID {request.ProductId} not found."));
            }
            return new ProductResponse
            {
                ProductId = product.Id,
                ProductName = product.ProductName,
                Description = product.Description,
                Price = Convert.ToDouble(product.Price),
                CategoryName = product.Category.CategoryName,
                BrandName = product.Brand.BrandName
            };
        }

        public override async Task GetAllProducts(Empty request, IServerStreamWriter<ProductResponse> responseStream, ServerCallContext context)
        {
            var products = await _context.Products
                .Include(p => p.Brand)
                .Include(p => p.Category)
                .ToListAsync();
            foreach (var product in products)
            {
                var productResponse = new ProductResponse
                {
                    ProductId = product.Id,
                    ProductName = product.ProductName,
                    Description = product.Description,
                    Price = Convert.ToDouble(product.Price),
                    CategoryName = product.Category.CategoryName,
                    BrandName = product.Brand.BrandName
                };
                await responseStream.WriteAsync(productResponse);
            }
        }
        public override async Task<ProductResponse> UpdateProduct(UpdateProductRequest request, ServerCallContext context)
            {
                var product = await _context.Products
                    .Include(p => p.Brand)
                    .Include(p => p.Category)
                    .FirstOrDefaultAsync(p => p.Id == request.ProductId);
                if (product == null)
                {
                    throw new RpcException(new Status(StatusCode.NotFound, $"Product with ID {request.ProductId} not found."));
                }
                product.ProductName = request.ProductName;
                product.Description = request.Description;
                product.Price = Convert.ToDecimal(request.Price);
                await _context.SaveChangesAsync();
                return new ProductResponse
                {
                    ProductId = product.Id,
                    ProductName = product.ProductName,
                    Description = product.Description,
                    Price = Convert.ToDouble(product.Price),
                    CategoryName = product.Category.CategoryName,
                    BrandName = product.Brand.BrandName
                };
        }

        public override async Task<Empty> DeleteProduct(DeleteProductRequest request, ServerCallContext context)
            {
                var product = await _context.Products.FindAsync(request.ProductId);
                if (product == null)
                {
                    throw new RpcException(new Status(StatusCode.NotFound, $"Product with ID {request.ProductId} not found."));
                }
                _context.Products.Remove(product);
                await _context.SaveChangesAsync();
                return new Empty();
            }

        public async override Task<Empty> AddProductList(IAsyncStreamReader<CreateProductRequest> requestStream, ServerCallContext context)
        {
            var productsToAdd = new List<Product>();

            await foreach(var req in requestStream.ReadAllAsync())
            {
                var brand = await _context.Brands.FirstOrDefaultAsync(b => b.BrandName == req.BrandName);
                if (brand == null)
                {
                    brand = new Brand { BrandName = req.BrandName };
                    _context.Brands.Add(brand);
                    await _context.SaveChangesAsync();
                }

                var category = await _context.Categories.FirstOrDefaultAsync(c => c.CategoryName == req.CategoryName);
                if (category == null)
                {
                    category = new Category { CategoryName = req.CategoryName };
                    _context.Categories.Add(category);
                    await _context.SaveChangesAsync();
                }

                var product = new Product
                {
                    ProductName = req.ProductName,
                    Description = req.Description,
                    Price=Convert.ToDecimal(req.Price),
                    BrandId=brand.BrandId,
                    CategoryId=category.CategoryId,

                };

                productsToAdd.Add(product);
            }

            if(productsToAdd.Any())
            {
                await _context.AddRangeAsync(productsToAdd);
                await _context.SaveChangesAsync();
            }

            return new Empty();
         
        }


        }
  }

