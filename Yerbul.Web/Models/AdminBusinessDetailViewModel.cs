using Yerbul.Domain.Entities;

namespace Yerbul.Web.Models;

public sealed record AdminBusinessDetailViewModel(
    AdminBusinessApplication Application,
    IEnumerable<AdminBusinessDecision> Decisions);
