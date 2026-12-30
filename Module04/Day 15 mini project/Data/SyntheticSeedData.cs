using Day15MiniProject.Abstractions;
using Day15MiniProject.Delivery;

namespace Day15MiniProject.Data;

public static class SyntheticSeedData
{
    // Strictly non-real example/invalid addresses for seeding only.
    public const string CustomerUserId = "user-seed-101";
    public const string CustomerName = "Abebe <img src=x onerror=alert(1)> Bikila";
    public const string CustomerEmail = "abebe.bikila@seed.invalid";
    public const string CustomerPhone = "+251900000101";
    public const string DeliveryArea = "Bole Sub-City";

    public const string OptedOutSubscriberId = "user-seed-202";
    public const string OptedOutSubscriberEmail = "subscriber.optedout@seed.invalid";
    public const string OptedOutSubscriberPhone = "+251900000202";

    public static InMemoryPreferenceStore CreatePreferences()
    {
        var store = new InMemoryPreferenceStore();
        // Subscriber opted out of non-transactional menu photo alerts on both channels,
        // yet transactional OrderPlaced / DeliveryConfirmationUploaded still bypass preference opt-out.
        store.SetPreference(OptedOutSubscriberId, NotificationChannelKind.Email, false);
        store.SetPreference(OptedOutSubscriberId, NotificationChannelKind.Sms, false);
        return store;
    }
}
