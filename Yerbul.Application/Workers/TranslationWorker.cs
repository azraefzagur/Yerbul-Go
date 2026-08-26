using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Yerbul.Domain.Interfaces;

namespace Yerbul.Application.Workers;

public class TranslationWorkerService : BackgroundService {
    private readonly ILogger<TranslationWorkerService> _logger;
    private readonly IServiceScopeFactory _scopeFactory;

    public TranslationWorkerService(
        ILogger<TranslationWorkerService> logger,
        IServiceScopeFactory scopeFactory) {
        _logger = logger;
        _scopeFactory = scopeFactory;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken) {
        _logger.LogInformation("Translation Worker Service running.");

        while (!stoppingToken.IsCancellationRequested) {
            try {
                using var scope = _scopeFactory.CreateScope();
                var queueRepository = scope.ServiceProvider.GetRequiredService<ITranslationQueueRepository>();
                var contentRepository = scope.ServiceProvider.GetRequiredService<IContentTranslationRepository>();

                var pendingItems = await queueRepository.GetPendingAsync(limit: 10);

                foreach (var item in pendingItems) {
                    var translatedText = $"[Translated-{item.TargetLang}] {item.SourceText}";

                    await contentRepository.UpsertAsync(new Domain.Entities.ContentTranslation {
                        EntityType = item.EntityType,
                        EntityId = item.EntityId,
                        FieldName = item.FieldName,
                        LanguageCode = item.TargetLang,
                        OriginalLang = item.SourceLang,
                        TranslatedText = translatedText,
                        IsAutoTranslated = true
                    });

                    await queueRepository.UpdateStatusAsync(item.Id, "completed");
                }
            }
            catch (Exception ex) {
                _logger.LogError(ex, "Error processing translation queue.");
            }

            await Task.Delay(5000, stoppingToken);
        }
    }
}
