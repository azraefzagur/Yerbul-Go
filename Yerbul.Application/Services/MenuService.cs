using Yerbul.Application.DTOs.Menu;
using Yerbul.Domain.Entities;
using Yerbul.Domain.Interfaces;

namespace Yerbul.Application.Services;

public class MenuService {
    private readonly IMenuRepository _menuRepository;

    public MenuService(IMenuRepository menuRepository) {
        _menuRepository = menuRepository;
    }

    public async Task<IEnumerable<MenuCategoryDto>> GetCategoriesAsync(int businessId) {
        var categories = await _menuRepository.GetCategoriesByBusinessIdAsync(businessId);
        var result = new List<MenuCategoryDto>();

        foreach (var c in categories) {
            var count = await _menuRepository.GetItemCountByCategoryIdAsync(c.Id, businessId);
            result.Add(new MenuCategoryDto {
                Id = c.Id,
                Name = c.Name,
                ImageUrl = c.ImageUrl,
                SortOrder = c.SortOrder,
                ItemCount = count
            });
        }
        return result;
    }

    public async Task<MenuCategory?> CreateCategoryAsync(int businessId, CreateMenuCategoryRequest request, string? imageUrl) {
        var category = new MenuCategory {
            BusinessId = businessId,
            Name = request.Name,
            ImageUrl = imageUrl,
            IsActive = true
        };
        
        try {
            var id = await _menuRepository.CreateCategoryAsync(category);
            category.Id = id;
            return category;
        } catch {
            // Might fail on UNIQUE constraint
            return null;
        }
    }

    public async Task<bool> UpdateCategoryAsync(int id, int businessId, UpdateMenuCategoryRequest request, string? newImageUrl) {
        var category = await _menuRepository.GetCategoryByIdAsync(id, businessId);
        if (category == null) return false;

        category.Name = request.Name;
        if (newImageUrl != null) category.ImageUrl = newImageUrl;
        category.UpdatedAt = DateTime.UtcNow;

        try {
            await _menuRepository.UpdateCategoryAsync(category);
            return true;
        } catch {
            return false;
        }
    }

    public async Task<(bool success, string message)> DeleteCategoryAsync(int id, int businessId) {
        var count = await _menuRepository.GetItemCountByCategoryIdAsync(id, businessId);
        if (count > 0) {
            return (false, $"Bu kategoride {count} ürün bulunuyor. Lütfen önce ürünleri silin veya taşıyın.");
        }

        await _menuRepository.DeleteCategoryAsync(id, businessId);
        return (true, "Kategori başarıyla silindi.");
    }

    public async Task<IEnumerable<MenuItemDto>> GetItemsAsync(int categoryId, int businessId) {
        var items = await _menuRepository.GetItemsByCategoryIdAsync(categoryId, businessId);
        return items.Select(i => new MenuItemDto {
            Id = i.Id,
            CategoryId = i.CategoryId,
            Name = i.Name,
            Description = i.Description,
            Price = i.Price,
            ImageUrl = i.ImageUrl,
            IsActive = i.IsActive
        });
    }

    public async Task<IEnumerable<MenuItemDto>> GetRecentItemsAsync(int businessId, int limit) {
        var items = await _menuRepository.GetRecentItemsAsync(businessId, limit);
        return items.Select(i => new MenuItemDto {
            Id = i.Id,
            CategoryId = i.CategoryId,
            Name = i.Name,
            Description = i.Description,
            Price = i.Price,
            ImageUrl = i.ImageUrl,
            IsActive = i.IsActive
        });
    }

    public async Task<MenuItem?> CreateItemAsync(int businessId, CreateMenuItemRequest request, string? imageUrl) {
        var category = await _menuRepository.GetCategoryByIdAsync(request.CategoryId, businessId);
        if (category == null) return null; // Ensure category belongs to the business

        var item = new MenuItem {
            BusinessId = businessId,
            CategoryId = request.CategoryId,
            Name = request.Name,
            Description = request.Description,
            Price = request.Price,
            ImageUrl = imageUrl,
            IsActive = request.IsActive
        };

        var id = await _menuRepository.CreateItemAsync(item);
        item.Id = id;
        return item;
    }

    public async Task<bool> UpdateItemAsync(int id, int businessId, UpdateMenuItemRequest request, string? newImageUrl) {
        var item = await _menuRepository.GetItemByIdAsync(id, businessId);
        if (item == null) return false;

        if (item.CategoryId != request.CategoryId) {
            var category = await _menuRepository.GetCategoryByIdAsync(request.CategoryId, businessId);
            if (category == null) return false;
            item.CategoryId = request.CategoryId;
        }

        item.Name = request.Name;
        item.Description = request.Description;
        item.Price = request.Price;
        item.IsActive = request.IsActive;
        if (newImageUrl != null) item.ImageUrl = newImageUrl;
        item.UpdatedAt = DateTime.UtcNow;

        await _menuRepository.UpdateItemAsync(item);
        return true;
    }

    public async Task<bool> DeleteItemAsync(int id, int businessId) {
        var item = await _menuRepository.GetItemByIdAsync(id, businessId);
        if (item == null) return false;

        await _menuRepository.DeleteItemAsync(id, businessId);
        return true;
    }

    public async Task<int> SaveMenuSourceAsync(int businessId, string type, string? sourceUrl, string? filePath, string? originalFileName) {
        var source = new MenuSource {
            BusinessId = businessId,
            Type = type,
            SourceUrl = sourceUrl,
            FilePath = filePath,
            OriginalFileName = originalFileName,
            Status = "pending"
        };
        var id = await _menuRepository.CreateSourceAsync(source);
        return id;
    }
}
