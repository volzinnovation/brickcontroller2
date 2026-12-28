using System;
using BrickController2.CreationManagement;
using BrickController2.CreationManagement.Sharing;
using Newtonsoft.Json;

// The parent entity is only an attribute target. No subscriptions or UI.
namespace BrickController2.CreationManagement { public sealed class Creation {} }
namespace Microsoft.Maui.ApplicationModel
{
    static class MainThread
    {
        public static void BeginInvokeOnMainThread(Action _) => throw new NotSupportedException();
    }
}

static class Program
{
    static JsonSerializerSettings Settings(bool finish)
    {
        var settings = new JsonSerializerSettings {
            NullValueHandling = NullValueHandling.Ignore,
            DefaultValueHandling = DefaultValueHandling.Ignore
        };
        settings.Converters.Add(finish
            ? new FinishedPayloadConverter<ControllerProfile>(settings)
            : new ShareablePayloadConverter<ControllerProfile>(settings));
        return settings;
    }

    static void Main()
    {
        var current = Settings(false);
        var proposed = Settings(true);
        foreach (var label in new[] { "A", "Ö", "O\u0308", "雪", "🚙", "A\nB", "\"", "تجربة" })
        foreach (var size in new[] { 1023, 1024, 1025 })
        {
            var profile = new ControllerProfile {
                Name = label, Id = 41, CreationId = 42,
                ControllerEvents = {
                    new ControllerEvent {
                        Id = 43, ControllerProfileId = 41,
                        ControllerId = "fixture", EventCode = "A",
                        ControllerActions = {
                            new ControllerAction {
                                Id = 44, ControllerEventId = 43, DeviceId = "example",
                                Channel = 1, AxisActiveZonePercent = 0
                            },
                            new ControllerAction {
                                DeviceId = "other", Channel = 2,
                                IsInvert = true, AxisActiveZonePercent = 70
                            }
                        }
                    }
                }
            };
            string Encode(ControllerProfile p) => JsonConvert.SerializeObject(p, current);
            profile.Name += new string('x', size - Encode(profile).Length);
            var body = Encode(profile);
            var item = new ShareablePayload<ControllerProfile>(profile);
            var original = JsonConvert.SerializeObject(item, current);
            var candidate = JsonConvert.SerializeObject(item, proposed);
            foreach (var packed in new[] { original, candidate })
            {
                // Both exports must be usable by the unmodified reader.
                var read = JsonConvert.DeserializeObject<ShareablePayload<ControllerProfile>>(packed, current)!;
                if (Encode(read.Payload) != body || read.Payload.Id != 0 || read.Payload.CreationId != 0)
                    throw new InvalidOperationException("Profile changed");
            }
            Console.WriteLine(JsonConvert.SerializeObject(new { label, size, body, original, candidate }));
        }
    }
}
