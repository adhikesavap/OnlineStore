using OnlineStore.Api.Models;

namespace OnlineStore.Api.Data;

/// <summary>
/// Something to look at in a new shop. The pictures are drawings in the client's public folder.
/// The category ids are the ones ApplicationDbContext creates.
/// </summary>
public static class SampleProducts
{
    private const int Clothing = 1, Electronics = 2, Footwear = 3, Groceries = 4, Mobiles = 5;

    public static IEnumerable<Product> All =>
    [
        New("Cotton T-shirt", Clothing, 499, 40, "t-shirt", "Soft combed cotton in a regular fit. Machine wash cold."),
        New("Straight Jeans", Clothing, 1_899, 25, "jeans", "Mid-rise denim with a little stretch, so they keep their shape."),
        New("Rain Jacket", Clothing, 2_299, 12, "rain-jacket", "Light, waterproof and packs into its own pocket."),
        New("Wireless Mouse", Electronics, 799, 30, "mouse", "Quiet clicks and a year on one AA battery."),
        New("Over-ear Headphones", Electronics, 3_499, 8, "headphones", "Closed-back sound with up to 30 hours of playback."),
        New("Power Bank 10,000 mAh", Electronics, 1_299, 18, "power-bank", "Charges a phone about twice. Two USB ports."),
        New("USB-C Charger 30 W", Electronics, 1_099, 2, "charger", "Fast charging for phones and small laptops. Cable included."),
        New("Running Shoes", Footwear, 2_999, 15, "running-shoes", "Cushioned road shoes with a breathable mesh upper."),
        New("Leather Sandals", Footwear, 1_199, 20, "sandals", "Two straps and a moulded footbed that softens with wear."),
        New("Basmati Rice 5 kg", Groceries, 649, 60, "rice", "Aged long-grain rice that cooks up light and separate."),
        New("Chilli Powder 200 g", Groceries, 89.50m, 100, "chilli-powder", "Ground from sun-dried red chillies. Medium hot."),
        New("Filter Coffee 500 g", Groceries, 349, 35, "coffee", "Dark roast with a touch of chicory, ground for a filter."),
        New("Smartphone 128 GB", Mobiles, 18_999, 6, "smartphone", "A 6.5-inch screen, two-day battery and a 50 MP camera."),
        New("Shockproof Phone Case", Mobiles, 399, 0, "phone-case", "Raised edges to protect the screen and camera.")
    ];

    private static Product New(string name, int categoryId, decimal price, int stock, string picture, string description) => new()
    {
        Name = name,
        CategoryId = categoryId,
        Price = price,
        Stock = stock,
        ImageUrl = $"/images/{picture}.svg",
        Description = description
    };
}
