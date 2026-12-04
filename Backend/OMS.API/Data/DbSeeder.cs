using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OMS.API.Models;

namespace OMS.API.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(
        AppDbContext context,
        IConfiguration configuration)
    {
        // Seed administrator
        if (!await context.Users.AnyAsync(x => x.Username == "admin"))
        {
            var password = configuration["Seed:AdminPassword"];

            if (string.IsNullOrWhiteSpace(password))
            {
                throw new InvalidOperationException(
                    "Seed:AdminPassword is not configured."
                );
            }

            var admin = new User
            {
                Username = "admin",
                CreatedAt = DateTime.UtcNow
            };

            var passwordHasher = new PasswordHasher<User>();

            admin.PasswordHash = passwordHasher.HashPassword(
                admin,
                password
            );

            context.Users.Add(admin);
        }

        // Seed customers
        var customers = new List<Customer>
        {
            new Customer
            {
                Code = "CST000001",
                Name = "Budi"
            },
            new Customer
            {
                Code = "CST000002",
                Name = "Andi"
            },
            new Customer
            {
                Code = "CST000003",
                Name = "Siti"
            }
        };

        foreach (var customer in customers)
        {
            var exists = await context.Customers.AnyAsync(
                x => x.Code == customer.Code
            );

            if (!exists)
            {
                context.Customers.Add(customer);
            }
        }

        // Seed products
        var products = new List<Product>
        {
            new Product
            {
                Code = "PRD000001",
                Name = "Mechanical Keyboard",
                StockQuantity = 15,
                Price = 450000
            },
            new Product
            {
                Code = "PRD000002",
                Name = "Wireless Mouse",
                StockQuantity = 30,
                Price = 150000
            },
            new Product
            {
                Code = "PRD000003",
                Name = "Monitor 24 Inch",
                StockQuantity = 20,
                Price = 1500000
            },
            new Product
            {
                Code = "PRD000004",
                Name = "USB Hub",
                StockQuantity = 50,
                Price = 125000
            },
            new Product
            {
                Code = "PRD000005",
                Name = "Headset",
                StockQuantity = 25,
                Price = 250000
            }
        };

        foreach (var product in products)
        {
            var exists = await context.Products.AnyAsync(
                x => x.Code == product.Code
            );

            if (!exists)
            {
                context.Products.Add(product);
            }
        }

        await context.SaveChangesAsync();
    }
}