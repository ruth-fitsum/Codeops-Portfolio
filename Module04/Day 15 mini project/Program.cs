using Day15MiniProject.Abstractions;
using Day15MiniProject.Background;
using Day15MiniProject.Channels;
using Day15MiniProject.Data;
using Day15MiniProject.Delivery;
using Day15MiniProject.Events;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

// Provider credentials (e.g., SMTP/SMS API keys) are bound from configuration/User Secrets,
// never hardcoded or stored in appsettings.json.
var builder = Host.CreateApplicationBuilder(args);

var outboxDir = builder.Configuration["Notifications:OutboxDirectory"] ?? "./outbox";
var deadLetters = new InMemoryDeadLetterStore();
var preferences = SyntheticSeedData.CreatePreferences();

int emailAttemptsForFirstEvent = 0;

var emailSender = new FileEmailSender(outboxDir);
var smsSender = new FileSmsSender(outboxDir);
var channels = new INotificationChannel[]
{
    new EmailNotificationChannel(emailSender),
    new SmsNotificationChannel(smsSender)
};

var dispatcher = new NotificationDispatcher(
    channels: channels,
    preferences: preferences,
    deadLetterStore: deadLetters,
    maxAttempts: 5,
    baseDelay: TimeSpan.FromMilliseconds(20),
    faultInjector: (kind, attempt) =>
    {
        if (kind == NotificationChannelKind.Email && emailAttemptsForFirstEvent < 2)
        {
            emailAttemptsForFirstEvent++;
            return true; // Simulate transient timeout/failure on first 2 email attempts
        }
        return false;
    });

var queue = new ChannelNotificationQueue();
builder.Services.AddSingleton(queue);
builder.Services.AddSingleton(dispatcher);
builder.Services.AddSingleton<IDeadLetterStore>(deadLetters);
builder.Services.AddSingleton<NotificationEventService>();
builder.Services.AddHostedService<NotificationWorker>();

using var host = builder.Build();
await host.StartAsync();

var eventService = host.Services.GetRequiredService<NotificationEventService>();
var utcNow = new DateTimeOffset(2026, 12, 14, 18, 50, 0, TimeSpan.Zero);

// 1. Transactional OrderPlaced (bypasses preferences, retries transient email failure, formats ETB + Addis time)
await eventService.RaiseOrderPlacedAsync(new OrderPlacedEvent(
    OrderId: Guid.NewGuid(),
    OrderCode: "ORD-9001",
    RecipientId: SyntheticSeedData.OptedOutSubscriberId,
    CustomerName: SyntheticSeedData.CustomerName,
    CustomerEmail: SyntheticSeedData.OptedOutSubscriberEmail,
    CustomerPhone: SyntheticSeedData.OptedOutSubscriberPhone,
    TotalEtb: 2499.5m,
    DeliveryArea: SyntheticSeedData.DeliveryArea,
    PlacedOnUtc: utcNow,
    IdempotencyKey: "evt-order-9001"
));

// 2. Transactional DeliveryConfirmationUploaded
await eventService.RaiseDeliveryConfirmationUploadedAsync(new DeliveryConfirmationUploadedEvent(
    DeliveryId: Guid.NewGuid(),
    DeliveryCode: "DEL-4002",
    RecipientId: SyntheticSeedData.CustomerUserId,
    RecipientName: SyntheticSeedData.CustomerName,
    RecipientEmail: SyntheticSeedData.CustomerEmail,
    RecipientPhone: SyntheticSeedData.CustomerPhone,
    DeliveryArea: SyntheticSeedData.DeliveryArea,
    UploadedAtUtc: utcNow,
    IdempotencyKey: "evt-delivery-4002"
));

// 3. Non-transactional MenuPhotoUpdated (respects preferences: skipped for opted-out user)
await eventService.RaiseMenuPhotoUpdatedAsync(new MenuPhotoUpdatedEvent(
    MenuItemId: Guid.NewGuid(),
    MenuItemCode: "MENU-12",
    MenuItemTitle: "Beyaynet <script>bad()</script>",
    SubscriberId: SyntheticSeedData.OptedOutSubscriberId,
    SubscriberEmail: SyntheticSeedData.OptedOutSubscriberEmail,
    SubscriberPhone: SyntheticSeedData.OptedOutSubscriberPhone,
    UpdatedAtUtc: utcNow,
    IdempotencyKey: "evt-menu-12"
));

await Task.Delay(250);
Console.WriteLine($"Delivered unique channel messages: {dispatcher.DeliveredCount}");
Console.WriteLine($"Dead-letter entries: {deadLetters.Entries.Count}");

await host.StopAsync();
