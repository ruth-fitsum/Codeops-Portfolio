using Day15Notifications.Notifications;
using Day15Notifications.Orders;

var customerName = "Selam <script>alert('xss')</script> Kebede";
var customerEmail = "selam.kebede@example.com";
var utcPlacedOn = new DateTimeOffset(2026, 12, 14, 18, 49, 0, TimeSpan.Zero);
var totalEtb = 1450.5m;

var fileSender = new FileEmailSender("./outbox");
int attemptCounter = 0;

var retryingSender = new RetryingEmailSender(
    inner: fileSender,
    maxAttempts: 4,
    baseDelay: TimeSpan.FromMilliseconds(50),
    simulateTimeoutAttempt: attempt =>
    {
        attemptCounter++;
        return Task.FromResult(attempt <= 2);
    });

var publisher = new InProcessOrderEventPublisher(retryingSender);
var orderService = new OrderService(publisher);

var placedEvent = await orderService.PlaceOrderAsync(
    orderNumber: "ORD-1042",
    customerName: customerName,
    customerEmail: customerEmail,
    totalEtb: totalEtb,
    placedOnUtc: utcPlacedOn);

var rendered = OrderConfirmedTemplate.Render(new OrderConfirmedModel(
    placedEvent.OrderNumber,
    placedEvent.CustomerName,
    placedEvent.CustomerEmail,
    placedEvent.TotalEtb,
    placedEvent.PlacedOnUtc));

Console.WriteLine("HTML encoded name check: " + !rendered.HtmlBody.Contains("<script>"));
Console.WriteLine("Formatted total: " + rendered.FormattedTotal);
Console.WriteLine("Addis local time: " + rendered.FormattedAddisTime);
Console.WriteLine("Attempts run: " + attemptCounter + ", Unique messages produced: " + retryingSender.ProducedMessageCount);

sealed class InProcessOrderEventPublisher(IEmailSender emailSender) : IOrderEventPublisher
{
    private readonly OrderPlacedEmailHandler _handler = new(emailSender);

    public Task PublishAsync(OrderPlacedEvent orderPlacedEvent, CancellationToken cancellationToken = default)
        => _handler.HandleAsync(orderPlacedEvent, cancellationToken);
}
