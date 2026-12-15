using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Dapper;
using Microsoft.Extensions.DependencyInjection;
using Rezerwo.Api.Infrastructure;

namespace Rezerwo.Api.Tests;

[TestFixture]
public sealed class WeeklyRoomCountTests
{
    private const string Field = "weekly_booking_count";
    private const string MidWeek = "2026-11-25T12:00:00Z";

    private static readonly Dictionary<int, int> MidWeekCounts = new()
    {
        [1] = 2,
        [2] = 1,
        [3] = 0,
        [4] = 0,
        [5] = 0,
        [7] = 2,
        [8] = 0,
        [9] = 0,
    };

    private static readonly int[] ActiveRoomIds = [1, 2, 3, 4, 5, 7, 8, 9];

    public static IEnumerable<TestCaseData> ClockCases()
    {
        yield return new TestCaseData(MidWeek, MidWeekCounts).SetName(
            "Counts_use_office_week_for_clock_in_the_middle_of_the_week"
        );
        yield return new TestCaseData("2026-11-30T04:30:00Z", MidWeekCounts).SetName(
            "Counts_use_previous_week_for_clock_on_monday_before_six_local"
        );
        yield return new TestCaseData(
            "2026-11-23T05:30:00Z",
            new Dictionary<int, int>(MidWeekCounts) { [7] = 1 }
        ).SetName("Counts_use_separate_week_bounds_for_warsaw_and_lisbon");
    }

    [TestCaseSource(nameof(ClockCases))]
    public async Task Admin_gets_weekly_counts_for_every_active_room(
        string now,
        Dictionary<int, int> expected
    )
    {
        using var app = await StartAsync(now);
        var rooms = await GetRoomsAsync(app, "/rooms", "9");

        Assert.That(Counts(rooms), Is.EquivalentTo(expected));
    }

    [Test]
    public async Task Clock_can_move_back_before_the_factory_default()
    {
        using var app = await StartAsync(MidWeek);

        Assert.That(app.Clock.GetUtcNow(), Is.EqualTo(DateTimeOffset.Parse(MidWeek)));
    }

    [Test]
    public async Task Office_manager_gets_counts_only_for_rooms_of_own_office()
    {
        using var app = await StartAsync(MidWeek);
        var rooms = await GetRoomsAsync(app, "/rooms", "7");

        Assert.That(Ids(rooms), Is.EquivalentTo(ActiveRoomIds));
        Assert.That(
            Counts(rooms),
            Is.EquivalentTo(MidWeekCounts.Where(c => c.Key <= 5).ToDictionary())
        );
        Assert.That(
            rooms.Where(r => r.GetProperty("office_id").GetInt32() == 2)
                .Any(r => r.TryGetProperty(Field, out _)),
            Is.False
        );
    }

    [TestCase("1")]
    [TestCase(null)]
    public async Task Employee_and_anonymous_request_do_not_get_the_count(string? userId)
    {
        using var app = await StartAsync(MidWeek);
        var rooms = await GetRoomsAsync(app, "/rooms", userId);

        Assert.That(Ids(rooms), Is.EquivalentTo(ActiveRoomIds));
        Assert.That(rooms.Any(r => r.TryGetProperty(Field, out _)), Is.False);
        Assert.That(rooms.All(r => r.EnumerateObject().Count() == 7), Is.True);
    }

    [Test]
    public async Task Office_filter_keeps_counts_for_filtered_rooms()
    {
        using var app = await StartAsync(MidWeek);
        var rooms = await GetRoomsAsync(app, "/rooms?officeId=2", "9");

        Assert.That(
            Counts(rooms),
            Is.EquivalentTo(new Dictionary<int, int> { [7] = 2, [8] = 0, [9] = 0 })
        );
    }

    [Test]
    public async Task Equipment_filter_ignores_case_and_keeps_counts()
    {
        using var app = await StartAsync(MidWeek);
        var rooms = await GetRoomsAsync(app, "/rooms?equipment=PROJEKTOR", "9");

        Assert.That(
            Counts(rooms),
            Is.EquivalentTo(new Dictionary<int, int> { [1] = 2, [7] = 2 })
        );
    }

    [Test]
    public async Task Other_routes_do_not_return_the_count()
    {
        using var app = await StartAsync(MidWeek);
        using var client = app.CreateClient();
        client.DefaultRequestHeaders.Add("X-User-Id", "9");

        foreach (var path in new[] { "/offices", "/rooms/1/availability?date=2026-11-23" })
        {
            using var response = await client.GetAsync(path);
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), path);
            Assert.That(await response.Content.ReadAsStringAsync(), Does.Not.Contain(Field), path);
        }
    }

    private static async Task<ApiFactory> StartAsync(string now)
    {
        var app = new ApiFactory();
        app.Clock.AdjustTime(DateTimeOffset.Parse(now));
        app.CreateClient().Dispose();
        await using var c = app.Services.GetRequiredService<Db>().Open();
        await c.ExecuteAsync("DELETE FROM bookings");
        await Insert(c, 1, "2026-11-23T05:00:00Z", "confirmed");
        await Insert(c, 1, "2026-11-30T05:00:00Z", "confirmed");
        await Insert(c, 1, "2026-11-23T04:00:00Z", "confirmed", hours: 2);
        await Insert(c, 1, "2026-11-25T10:00:00Z", "cancelled");
        await Insert(c, 1, "2026-11-25T10:00:00Z", "confirmed");
        await Insert(c, 2, "2026-11-23T05:30:00Z", "confirmed");
        await Insert(c, 2, "2026-11-30T05:30:00Z", "confirmed");
        await Insert(c, 7, "2026-11-23T06:00:00Z", "confirmed");
        await Insert(c, 7, "2026-11-30T06:00:00Z", "confirmed");
        await Insert(c, 7, "2026-11-23T05:30:00Z", "confirmed");
        await Insert(c, 7, "2026-11-30T05:30:00Z", "confirmed");
        await Insert(c, 8, "2026-11-25T10:00:00Z", "cancelled");
        return app;
    }

    private static Task Insert(
        Microsoft.Data.Sqlite.SqliteConnection c,
        int room,
        string startsAtUtc,
        string status,
        int hours = 1
    )
    {
        var start = DateTimeOffset.Parse(startsAtUtc);
        return c.ExecuteAsync(
            "INSERT INTO bookings(room_id,organizer_id,cost_center_id,title,attendees_count,"
                + "starts_at_utc,ends_at_utc,status,cost_minor,created_at_utc) "
                + "VALUES(@room,1,1,'REZ-101',1,@start,@end,@status,0,@start)",
            new
            {
                room,
                start = start.UtcDateTime,
                end = start.AddHours(hours).UtcDateTime,
                status,
            }
        );
    }

    private static async Task<JsonElement[]> GetRoomsAsync(
        ApiFactory app,
        string path,
        string? userId
    )
    {
        using var client = app.CreateClient();
        if (userId is not null)
            client.DefaultRequestHeaders.Add("X-User-Id", userId);
        using var response = await client.GetAsync(path);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        return (await response.Content.ReadFromJsonAsync<JsonElement[]>())!;
    }

    private static int[] Ids(JsonElement[] rooms) =>
        rooms.Select(r => r.GetProperty("id").GetInt32()).ToArray();

    private static Dictionary<int, int> Counts(JsonElement[] rooms) =>
        rooms
            .Where(r => r.TryGetProperty(Field, out _))
            .ToDictionary(r => r.GetProperty("id").GetInt32(), r => r.GetProperty(Field).GetInt32());
}
