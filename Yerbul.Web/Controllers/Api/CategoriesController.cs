using Microsoft.AspNetCore.Mvc;
using Yerbul.Infrastructure.Data;
using Dapper;

namespace Yerbul.Web.Controllers.Api;

public class CategoryDto {
    public int Id { get; set; }
    public string Name { get; set; }
    public string Slug { get; set; }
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
        var sql = "SELECT Id, Name, Slug FROM Categories ORDER BY Id ASC";
        var categories = await connection.QueryAsync<CategoryDto>(sql);
        return Ok(categories);
    }
}
