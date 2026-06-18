using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace WorkPac.Applications.Integration.Tests;

public class ApplicationsApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Url = "/v1/applications";

    private static HttpRequestMessage Request(
        HttpMethod method, string url, string user, string role,
        object? body = null, string? ifMatch = null)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Add("X-Debug-User", user);
        request.Headers.Add("X-Debug-Role", role);
        if (ifMatch is not null) request.Headers.TryAddWithoutValidation("If-Match", $"\"{ifMatch}\"");
        if (body is not null) request.Content = JsonContent.Create(body);
        return request;
    }

    private static async Task<JsonElement> JsonAsync(HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;

    private async Task SeedEligible(string job, string candidate)
    {
        await factory.SeedJobAsync(job, "rec-owner", ["WhiteCard"], new DateOnly(2026, 8, 1));
        await factory.SeedCandidateAsync(candidate, true, new WorkPac.Applications.Domain.JobApplications.Ticket("WhiteCard", new DateOnly(2027, 1, 1)));
    }

    private async Task<(string id, string etag)> SubmitAsync(string candidate, string job)
    {
        var resp = await factory.CreateClient().SendAsync(
            Request(HttpMethod.Post, Url, candidate, "Candidate", new { candidateRef = candidate, jobRef = job }));
        resp.EnsureSuccessStatusCode();
        var body = await JsonAsync(resp);
        return (body.GetProperty("id").GetString()!, resp.Headers.ETag!.Tag.Trim('"'));
    }

    private static Task<HttpResponseMessage> TransitionAsync(
        HttpClient client, string id, string to, string etag, string? reason = null) =>
        client.SendAsync(Request(HttpMethod.Post, $"{Url}/{id}/transitions", "rec-owner", "Recruiter",
            new { to, reason }, ifMatch: etag));

    [Fact]
    public async Task Submit_returns_201_with_etag_and_server_assigned_recruiter()
    {
        const string job = "job-submit", cand = "cand-submit";
        await SeedEligible(job, cand);

        var resp = await factory.CreateClient().SendAsync(
            Request(HttpMethod.Post, Url, cand, "Candidate", new { candidateRef = cand, jobRef = job }));

        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
        Assert.Equal("\"1\"", resp.Headers.ETag!.Tag);
        var body = await JsonAsync(resp);
        Assert.Equal("Submitted", body.GetProperty("status").GetString());
        Assert.Equal("rec-owner", body.GetProperty("recruiterRef").GetString());  // from the job snapshot
    }

    [Fact]
    public async Task Duplicate_submit_returns_409()
    {
        const string job = "job-dupe", cand = "cand-dupe";
        await SeedEligible(job, cand);
        await SubmitAsync(cand, job);

        var resp = await factory.CreateClient().SendAsync(
            Request(HttpMethod.Post, Url, cand, "Candidate", new { candidateRef = cand, jobRef = job }));

        Assert.Equal(HttpStatusCode.Conflict, resp.StatusCode);
    }

    [Fact]
    public async Task Submit_for_another_candidate_returns_403()
    {
        const string job = "job-own", cand = "cand-own";
        await SeedEligible(job, cand);

        var resp = await factory.CreateClient().SendAsync(
            Request(HttpMethod.Post, Url, "cand-someone-else", "Candidate", new { candidateRef = cand, jobRef = job }));

        Assert.Equal(HttpStatusCode.Forbidden, resp.StatusCode);
    }

    [Fact]
    public async Task Transition_without_if_match_returns_428()
    {
        const string job = "job-428", cand = "cand-428";
        await SeedEligible(job, cand);
        var (id, _) = await SubmitAsync(cand, job);

        var client = factory.CreateClient();
        var resp = await client.SendAsync(Request(HttpMethod.Post, $"{Url}/{id}/transitions", "rec-owner", "Recruiter",
            new { to = "Screening", reason = (string?)null }));

        Assert.Equal((HttpStatusCode)428, resp.StatusCode);
    }

    [Fact]
    public async Task Transition_with_stale_if_match_returns_412()
    {
        const string job = "job-412", cand = "cand-412";
        await SeedEligible(job, cand);
        var (id, _) = await SubmitAsync(cand, job);

        var resp = await TransitionAsync(factory.CreateClient(), id, "Screening", "999");

        Assert.Equal(HttpStatusCode.PreconditionFailed, resp.StatusCode);
    }

    [Fact]
    public async Task Illegal_transition_returns_422_problem_details_with_type()
    {
        const string job = "job-illegal", cand = "cand-illegal";
        await SeedEligible(job, cand);
        var (id, etag) = await SubmitAsync(cand, job);

        var resp = await TransitionAsync(factory.CreateClient(), id, "Placed", etag);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, resp.StatusCode);
        var body = await JsonAsync(resp);
        Assert.Equal("https://problems.workpac.dev/illegal_transition", body.GetProperty("type").GetString());
    }

    [Fact]
    public async Task Full_funnel_to_placed_creates_placement_with_snapshotted_rates()
    {
        const string job = "job-place", cand = "cand-place";
        await SeedEligible(job, cand);
        var (id, _) = await SubmitAsync(cand, job);
        var client = factory.CreateClient();

        Assert.Equal(HttpStatusCode.OK, (await TransitionAsync(client, id, "Screening", "1")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await TransitionAsync(client, id, "Mobilisation", "2")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await TransitionAsync(client, id, "Placed", "3")).StatusCode);

        var placement = await JsonAsync(await client.SendAsync(
            Request(HttpMethod.Get, $"{Url}/{id}/placement", "rec-owner", "Recruiter")));
        Assert.Equal(45.50m, placement.GetProperty("payRate").GetProperty("amount").GetDecimal());
        Assert.Equal("Active", placement.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Placing_an_ineligible_candidate_returns_422()
    {
        const string job = "job-inelig", cand = "cand-inelig";
        await factory.SeedJobAsync(job, "rec-owner", ["WhiteCard"], new DateOnly(2026, 8, 1));
        await factory.SeedCandidateAsync(cand, rightToWork: false);   // no right to work
        var (id, _) = await SubmitAsync(cand, job);
        var client = factory.CreateClient();

        await TransitionAsync(client, id, "Screening", "1");
        await TransitionAsync(client, id, "Mobilisation", "2");
        var resp = await TransitionAsync(client, id, "Placed", "3");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, resp.StatusCode);
        var body = await JsonAsync(resp);
        Assert.Equal("https://problems.workpac.dev/eligibility_not_met", body.GetProperty("type").GetString());
    }
}
