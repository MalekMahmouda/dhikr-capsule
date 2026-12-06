using DhikrCapsule.Core;

var riyadhTimeZone = TimeZoneInfo.CreateCustomTimeZone(
    "Riyadh+03", TimeSpan.FromHours(3), "Riyadh +03", "Riyadh +03");
var date = new DateTime(2026, 11, 19);
var times = PrayerTimesEngine.Calculate(date, 24.7136, 46.6753, riyadhTimeZone);
if (times.Count != 5) throw new Exception("Expected five daily prayers.");
for (var i = 1; i < times.Count; i++)
    if (times[i].LocalTime <= times[i - 1].LocalTime) throw new Exception("Prayer times are not strictly ordered.");
if (times[0].LocalTime.Hour is < 2 or > 6) throw new Exception($"Riyadh Fajr out of expected range: {times[0].LocalTime:T}");
if (times[1].LocalTime.Hour is < 10 or > 14) throw new Exception($"Riyadh Dhuhr out of expected range: {times[1].LocalTime:T}");
if (times[2].LocalTime.Hour is < 13 or > 17) throw new Exception($"Riyadh Asr out of expected range: {times[2].LocalTime:T}");
if (Math.Abs((times[4].LocalTime - times[3].LocalTime).TotalMinutes - 90) > 0.01)
    throw new Exception("Isha must be 90 minutes after Maghrib by the stated convention.");
if (!PrayerTimesEngine.MethodName.Contains("Umm al-Qura", StringComparison.Ordinal)) throw new Exception("Calculation method label missing.");

var springForward = TimeZoneInfo.TransitionTime.CreateFloatingDateRule(new DateTime(1, 1, 1, 2, 0, 0), 3, 2, DayOfWeek.Sunday);
var fallBack = TimeZoneInfo.TransitionTime.CreateFloatingDateRule(new DateTime(1, 1, 1, 2, 0, 0), 11, 1, DayOfWeek.Sunday);
var dstRule = TimeZoneInfo.AdjustmentRule.CreateAdjustmentRule(
    new DateTime(2007, 1, 1), new DateTime(2030, 12, 31), TimeSpan.FromHours(1), springForward, fallBack);
var easternTimeZone = TimeZoneInfo.CreateCustomTimeZone(
    "Test-Eastern", TimeSpan.FromHours(-5), "Test Eastern", "Test Eastern Standard", "Test Eastern Daylight", new[] { dstRule });
var dstTimes = PrayerTimesEngine.Calculate(new DateTime(2026, 3, 8), 40.7128, -74.0060, easternTimeZone);
var dstMaghrib = dstTimes.Single(prayer => prayer.Name == "Maghrib").LocalTime;
if (dstMaghrib.Hour is < 18 or > 19)
    throw new Exception($"Spring-forward Maghrib should use the daylight UTC offset, not midnight's standard offset: {dstMaghrib:HH:mm}");
if (easternTimeZone.GetUtcOffset(DateTime.SpecifyKind(dstMaghrib, DateTimeKind.Unspecified)) != TimeSpan.FromHours(-4))
    throw new Exception("Spring-forward Maghrib was not converted with the daylight offset.");

var threw = false;
try { PrayerTimesEngine.Calculate(date, 91, 0, riyadhTimeZone); }
catch (ArgumentOutOfRangeException) { threw = true; }
if (!threw) throw new Exception("Latitude bounds were not validated.");

var sunrise = PrayerTimesEngine.CalculateSunrise(date, 24.7136, 46.6753, riyadhTimeZone);
if (sunrise <= times[0].LocalTime || sunrise >= times[1].LocalTime)
    throw new Exception($"Sunrise must fall between Fajr and Dhuhr: {sunrise:T}");
if (sunrise.Hour is < 4 or > 8) throw new Exception($"Riyadh sunrise out of expected range: {sunrise:T}");

// UpdateVersion: release tags compare against the running version.
if (!UpdateVersion.TryParseTag("v1.1.0", out var parsedTag) || parsedTag != new Version(1, 1, 0, 0))
    throw new Exception("Tag parsing failed for v1.1.0.");
if (!UpdateVersion.IsNewer("v1.1.0", new Version(1, 0, 0))) throw new Exception("v1.1.0 must count as newer than 1.0.0.");
if (UpdateVersion.IsNewer("v1.0.0", new Version(1, 0, 0))) throw new Exception("Same version must not count as newer.");
if (UpdateVersion.IsNewer("v1.0.0", new Version(1, 1, 0))) throw new Exception("Older tag must not count as newer.");
if (!UpdateVersion.IsNewer("v1.2.0-beta", new Version(1, 1, 0))) throw new Exception("Suffixed tag should parse to its version.");
if (UpdateVersion.IsNewer("not-a-version", new Version(1, 0, 0))) throw new Exception("Garbage tags must not count as newer.");
if (!UpdateVersion.IsNewer("v1.1", new Version(1, 0, 0)) || UpdateVersion.IsNewer("v1.1", new Version(1, 1, 0)))
    throw new Exception("Two-part tags must normalize against four-part assembly versions.");

// DisplayModes: the window placement setting normalizes to a known mode.
if (DisplayModes.Normalize("dock") != DisplayModes.Dock) throw new Exception("dock must stay dock.");
if (DisplayModes.Normalize("TOPMOST") != DisplayModes.Topmost) throw new Exception("Casing must not matter.");
if (DisplayModes.Normalize(null) != DisplayModes.Desktop) throw new Exception("Missing setting must default to desktop.");
if (DisplayModes.Normalize("garbage") != DisplayModes.Desktop) throw new Exception("Unknown modes must fall back to desktop.");
if (DisplayModes.Normalize("topmost") == DisplayModes.Desktop) throw new Exception("topmost must not collapse into desktop.");

// Qibla: bearing from known cities points toward the Kaaba.
var riyadhQibla = Qibla.BearingFrom(24.7136, 46.6753);
if (riyadhQibla is < 240 or > 250) throw new Exception($"Riyadh qibla should face WSW: {riyadhQibla:0.#}");
var newYorkQibla = Qibla.BearingFrom(40.7128, -74.0060);
if (newYorkQibla is < 50 or > 65) throw new Exception($"New York qibla should face NE: {newYorkQibla:0.#}");
var meccaQibla = Qibla.BearingFrom(21.422487, 39.826206);
if (meccaQibla is < 0 or >= 360) throw new Exception("Qibla bearing must normalize to [0, 360).");

Console.WriteLine($"Qibla check: Riyadh {riyadhQibla:0.#} deg, New York {newYorkQibla:0.#} deg");
Console.WriteLine("PASS: update-version parsing and comparison verified.");
Console.WriteLine("PASS: display-mode normalization verified.");
Console.WriteLine($"Sunrise check: Riyadh sunrise {sunrise:HH:mm}");
Console.WriteLine("PASS: Riyadh prayer ranges, strict order, 90-minute Isha, coordinate bounds, and DST-aware New York sunset verified.");
Console.WriteLine(string.Join(" | ", times.Select(t => $"{t.Name} {t.LocalTime:HH:mm}")));
Console.WriteLine($"DST check: New York Maghrib {dstMaghrib:HH:mm} daylight time");
