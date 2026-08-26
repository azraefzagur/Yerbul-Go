using System.Runtime.Serialization;

namespace Yerbul.Domain.Enums;

public enum AccountType {
    [EnumMember(Value = "individual")] Individual,
    [EnumMember(Value = "corporate")] Corporate
}

public enum UserRole {
    [EnumMember(Value = "user")] User,
    [EnumMember(Value = "business_owner")] BusinessOwner,
    [EnumMember(Value = "admin")] Admin
}

public enum TranslationEntityType {
    [EnumMember(Value = "business")] Business,
    [EnumMember(Value = "campaign")] Campaign,
    [EnumMember(Value = "review")] Review,
    [EnumMember(Value = "help_article")] HelpArticle,
    [EnumMember(Value = "footer_page")] FooterPage,
    [EnumMember(Value = "category")] Category
}

public enum TranslationStatus {
    [EnumMember(Value = "pending")] Pending,
    [EnumMember(Value = "processing")] Processing,
    [EnumMember(Value = "completed")] Completed,
    [EnumMember(Value = "failed")] Failed
}

public enum CampaignStatus {
    [EnumMember(Value = "draft")] Draft,
    [EnumMember(Value = "pending_payment")] PendingPayment,
    [EnumMember(Value = "pending_activation")] PendingActivation,
    [EnumMember(Value = "active")] Active,
    [EnumMember(Value = "inactive")] Inactive
}

public enum PaymentKind {
    [EnumMember(Value = "campaign")] Campaign,
    [EnumMember(Value = "doping")] Doping,
    [EnumMember(Value = "business_registration")] BusinessRegistration,
    [EnumMember(Value = "category_doping")] CategoryDoping
}

public enum PaymentStatus {
    [EnumMember(Value = "pending")] Pending,
    [EnumMember(Value = "succeeded")] Succeeded,
    [EnumMember(Value = "failed")] Failed
}

public enum NotificationType {
    [EnumMember(Value = "campaign")] Campaign,
    [EnumMember(Value = "favorite")] Favorite,
    [EnumMember(Value = "admin_campaign_request")] AdminCampaignRequest,
    [EnumMember(Value = "admin_business_request")] AdminBusinessRequest
}

public enum TargetAudience {
    [EnumMember(Value = "all")] All,
    [EnumMember(Value = "user")] User,
    [EnumMember(Value = "business_owner")] BusinessOwner
}

public enum FooterSection {
    [EnumMember(Value = "general")] General,
    [EnumMember(Value = "legal")] Legal,
    [EnumMember(Value = "corporate")] Corporate
}

public enum GalleryCategory {
    [EnumMember(Value = "general")] General,
    [EnumMember(Value = "interior")] Interior,
    [EnumMember(Value = "exterior")] Exterior,
    [EnumMember(Value = "products")] Products,
    [EnumMember(Value = "menu")] Menu
}

public enum ReviewSentiment {
    [EnumMember(Value = "positive")] Positive,
    [EnumMember(Value = "neutral")] Neutral,
    [EnumMember(Value = "negative")] Negative
}
