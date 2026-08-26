namespace Yerbul.Domain.Entities;

public class AIConversation {
    public int Id { get; set; }
    public int UserId { get; set; }
    public string? Title { get; set; }
    public string LanguageCode { get; set; } = "tr";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class AIMessage {
    public int Id { get; set; }
    public int ConversationId { get; set; }
    public string Role { get; set; } = string.Empty; // user | assistant
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class AIRecommendation {
    public int Id { get; set; }
    public int ConversationId { get; set; }
    public int BusinessId { get; set; }
    public int Rank { get; set; }
    public string? ReasonSummary { get; set; }
    public bool WasClicked { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
