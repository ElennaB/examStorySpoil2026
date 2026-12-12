namespace StorySpoilQAExam2026;
using StorySpoilQAExam2026.DTO;
using RestSharp;
using RestSharp.Authenticators;
using System.Net;
using System.Text.Json;

public class Tests
{
    private const string BaseUrl = "http://144.91.123.158:100/";
    private const string Username = "elena123";
    private const string Password = "elena123";

    private static RestClient client = null;
    private static string? lastCreatedStoryID;

    [OneTimeSetUp]
    public async Task Authenticate()
    {
        var loginClient = new RestClient(BaseUrl);
        var loginRequest = new RestRequest("/api/User/Authentication", Method.Post);
        loginRequest.AddJsonBody(new
        {
            userName = Username,
            password = Password,
        });
        RestResponse loginResponse = await loginClient.ExecuteAsync(loginRequest);

        Assert.That(loginResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK), "Authentication failed");
        Assert.That(loginResponse.Content, Is.Not.Null.And.Not.Empty, "Authentication response data is null or empty");

        using JsonDocument document = JsonDocument.Parse(loginResponse.Content);
        string? token = document.RootElement.GetProperty("accessToken").GetString();

        Assert.That(token, Is.Not.Null.And.Not.Empty, "Access token is null or empty");


        client = new RestClient(new RestClientOptions(BaseUrl)
        {
            Authenticator = new JwtAuthenticator(token)
        });
    }

    [OneTimeTearDown]
    public void DisposeClient()
    {
        client?.Dispose();
    }



[Test, Order(1)]
    public async Task CreateStory_WithRequeriedFields_ShouldSucceded()
    {
        var request = new RestRequest("/api/Story/Create", Method.Post);
        request.AddJsonBody(new StoryDTO
        {
            Title = "Test story",
            Description = "Story created by an automated test.",
            Url = ""
        });

        RestResponse<ApiResponseDTO> response = await client.ExecuteAsync<ApiResponseDTO>(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created), response.Content);
        Assert.That(response.Data, Is.Not.Null, response.Content);
        Assert.That(response.Data.Msg, Is.EqualTo("Successfully created!"));
        Assert.That(response.Data.StoryID, Is.Not.Null.And.Not.Empty, "Created story ID was not returned");
        lastCreatedStoryID = response.Data.StoryID;
    }

    [Test, Order(2)]
    public async Task EditStory_ThatWasCreated_ShouldSucceed()
    {
        Assert.That(lastCreatedStoryID, Is.Not.Null.And.Not.Empty,
            "CreateStory test must run first and return a story ID");

        var request = new RestRequest($"/api/Story/Edit/{lastCreatedStoryID}", Method.Put);
        request.AddJsonBody(new StoryDTO
        {
            Title = "string",
            Description = "string",
            Url = "https://media1.giphy.com/media/v1.Y2lkPTc5MGI3NjExcWluaDFxM2pmYXZ1ZWxsM3JkaGh2NTFrYmk0OTFlNDN2MnVwNHY4diZlcD12MV9pbnRlcm5hbF9naWZfYnlfaWQmY3Q9Zw/IRFQYGCokErS0/giphy.gif"
        });

        RestResponse<ApiResponseDTO> response = await client.ExecuteAsync<ApiResponseDTO>(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), response.Content);
        Assert.That(response.Data, Is.Not.Null, response.Content);
        Assert.That(response.Data.Msg, Is.EqualTo("Successfully edited"));
    }

    [Test, Order(3)]
    public async Task GetAllStories_ShouldReturnNonEmptyArray()
    {
        var request = new RestRequest("/api/Story/All", Method.Get);
        RestResponse response = await client.ExecuteAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), response.Content);
        Assert.That(response.Content, Is.Not.Null.And.Not.Empty, "Stories response is empty");

        using JsonDocument document = JsonDocument.Parse(response.Content!);
        Assert.That(document.RootElement.ValueKind, Is.EqualTo(JsonValueKind.Array),
            "Stories response should be a JSON array");
        Assert.That(document.RootElement.GetArrayLength(), Is.GreaterThan(0),
            "Stories array should contain at least one story");
    }

    [Test, Order(4)]
    public async Task DeleteStory_ThatWasCreated_ShouldSucceed()
    {
        Assert.That(lastCreatedStoryID, Is.Not.Null.And.Not.Empty,
            "CreateStory test must run first and return a story ID");

        var request = new RestRequest($"/api/Story/Delete/{lastCreatedStoryID}", Method.Delete);
        RestResponse<ApiResponseDTO> response = await client.ExecuteAsync<ApiResponseDTO>(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), response.Content);
        Assert.That(response.Data, Is.Not.Null, response.Content);
        Assert.That(response.Data.Msg, Is.EqualTo("Deleted successfully!"));
    }

    [Test, Order(5)]
    public async Task CreateStory_WithoutRequiredFields_ShouldReturnBadRequest()
    {
        var request = new RestRequest("/api/Story/Create", Method.Post);
        request.AddJsonBody(new
        {
            url = "https://media1.giphy.com/media/IRFQYGCokErS0/giphy.gif"
        });

        RestResponse response = await client.ExecuteAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest), response.Content);
    }

    [Test, Order(6)]
    public async Task EditNonExistingStory_ShouldReturnNotFound()
    {
        string nonExistingStoryId = Guid.NewGuid().ToString();
        var request = new RestRequest($"/api/Story/Edit/{nonExistingStoryId}", Method.Put);
        request.AddJsonBody(new StoryDTO
        {
            Title = "Updated story",
            Description = "Attempt to edit a story that does not exist.",
            Url = "https://media1.giphy.com/media/IRFQYGCokErS0/giphy.gif"
        });

        RestResponse<ApiResponseDTO> response = await client.ExecuteAsync<ApiResponseDTO>(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound), response.Content);
        Assert.That(response.Data, Is.Not.Null, response.Content);
        Assert.That(response.Data.Msg, Does.Contain("No spoilers"));
    }

    [Test, Order(7)]
    public async Task DeleteNonExistingStory_ShouldReturnBadRequest()
    {
        string nonExistingStoryId = Guid.NewGuid().ToString();
        var request = new RestRequest($"/api/Story/Delete/{nonExistingStoryId}", Method.Delete);

        RestResponse response = await client.ExecuteAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest), response.Content);
        Assert.That(response.Content, Does.Contain("Unable to delete this story spoiler!"));
    }
}
