using Yerbul.Domain.Entities;

namespace Yerbul.Domain.Interfaces;

public interface IMenuRepository {
    Task<IEnumerable<MenuCategory>> GetCategoriesByBusinessIdAsync(int businessId);
    Task<bool> ReorderCategoriesAsync(int businessId, IReadOnlyList<int> categoryIds);
    Task<MenuCategory?> GetCategoryByIdAsync(int id, int businessId);
    Task<int> CreateCategoryAsync(MenuCategory category);
    Task UpdateCategoryAsync(MenuCategory category);
    Task DeleteCategoryAsync(int id, int businessId);

    Task<IEnumerable<MenuItem>> GetItemsByCategoryIdAsync(int categoryId, int businessId);
    Task<IEnumerable<MenuItem>> GetRecentItemsAsync(int businessId, int limit);
    Task<MenuItem?> GetItemByIdAsync(int id, int businessId);
    Task<int> CreateItemAsync(MenuItem item);
    Task UpdateItemAsync(MenuItem item);
    Task DeleteItemAsync(int id, int businessId);
    Task DeleteItemsByCategoryIdAsync(int categoryId, int businessId);

    Task<int> GetItemCountByCategoryIdAsync(int categoryId, int businessId);

    Task<int> CreateSourceAsync(MenuSource source);
    Task<IEnumerable<MenuSource>> GetSourcesByBusinessIdAsync(int businessId);
    Task<MenuSource?> GetSourceByIdAsync(int id, int businessId);
    Task UpdateSourceAsync(MenuSource source);
    Task DeleteSourceAsync(int id, int businessId);

}
