using Microsoft.AspNetCore.Mvc;
using Yerbul.Infrastructure.Data;
using Dapper;
using System.Text.Json.Serialization;

namespace Yerbul.Web.Controllers.Api;

public class CategoryDto {
    [JsonPropertyName("id")]
    public int Id { get; set; }
    [JsonPropertyName("name")]
    public string Name { get; set; }
    [JsonPropertyName("slug")]
    public string Slug { get; set; }
    [JsonPropertyName("mapIcon")]
    public string MapIcon { get; set; }
    [JsonPropertyName("image")]
    public string Image { get; set; }
}

[ApiController]
[Route("api/[controller]")]
public class CategoriesController : ControllerBase {
    
    private readonly IDbConnectionFactory _dbConnectionFactory;

    public CategoriesController(IDbConnectionFactory dbConnectionFactory) {
        _dbConnectionFactory = dbConnectionFactory;
    }

    [HttpGet]
    public async Task<IActionResult> GetCategories() {
        using var connection = _dbConnectionFactory.CreateConnection();
        var sql = "SELECT Id, Name, Slug, MapIcon, Image FROM Categories WHERE IsActive = 1 ORDER BY SortOrder ASC, Id ASC";
        var categories = await connection.QueryAsync<CategoryDto>(sql);
        return Ok(categories);
    }
}
