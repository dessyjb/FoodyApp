using Foody.Models;
using RestSharp;
using RestSharp.Authenticators;
using NUnit.Framework;
using RestSharp;
using RestSharp.Authenticators;
using System;
using System.Collections.Generic;
using System.Net;
using System.Text.Json;
using System.Threading.Tasks;


namespace Foody
{
    [TestFixture]

public class FoodTests
{
    private RestClient client = null!;

    private const string BaseUrl = "http://144.91.123.158:81";

    private const string Username = "SoftUniQA26";
    private const string Password = "12341234";

    private static string? foodId;

    [OneTimeSetUp]
    public async Task Setup()
    {
        var loginClient = new RestClient(BaseUrl);

        var loginRequest = new RestRequest(
            "/api/User/Authentication",
            Method.Post);

        loginRequest.AddJsonBody(new
        {
            username = Username,
            password = Password
        });

        var loginResponse =
            await loginClient.ExecuteAsync(loginRequest);

        Assert.That(
            loginResponse.IsSuccessful,
            Is.True,
            $"Authentication failed: {loginResponse.Content}");

        Assert.That(
            loginResponse.Content,
            Is.Not.Null.And.Not.Empty);

        string token;

        using (var document =
            JsonDocument.Parse(loginResponse.Content!))
        {
            var root = document.RootElement;

            if (root.ValueKind == JsonValueKind.String)
            {
                token = root.GetString()!;
            }
            else if (root.TryGetProperty("token", out var tokenElement))
            {
                token = tokenElement.GetString()!;
            }
            else if (root.TryGetProperty("accessToken", out var accessToken))
            {
                token = accessToken.GetString()!;
            }
            else
            {
                throw new Exception(
                    "JWT token was not found in the login response.");
            }
        }

        Assert.That(token, Is.Not.Null.And.Not.Empty);

        var options = new RestClientOptions(BaseUrl)
        {
            Authenticator = new JwtAuthenticator(token)
        };

        client = new RestClient(options);

        loginClient.Dispose();
    }

    // 1.3 Create a New Food with Required Fields

    [Test]
    [Order(1)]
    public async Task CreateFood_WithRequiredFields_ShouldReturnCreated()
    {
        var request = new RestRequest(
            "/api/Food/Create",
            Method.Post);

        var food = new FoodDTO
        {
            Name = "Pizza",
            Description = "Delicious pizza with cheese",
            Url = ""
        };

        request.AddJsonBody(food);

        var response = await client.ExecuteAsync(request);

        Assert.That(
            response.StatusCode,
            Is.EqualTo(HttpStatusCode.Created));

        Assert.That(
            response.Content,
            Is.Not.Null.And.Not.Empty);

        var responseData =
            JsonSerializer.Deserialize<ApiResponseDTO>(
                response.Content!,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

        Assert.That(responseData, Is.Not.Null);

        Assert.That(
            responseData!.FoodId,
            Is.Not.Null.And.Not.Empty);

        foodId = responseData.FoodId;
    }

    // 1.4 Edit the Food That Was Created

    [Test]
    [Order(2)]
    public async Task EditFood_WithValidId_ShouldReturnOK()
    {
        Assert.That(foodId, Is.Not.Null.And.Not.Empty);

        var request = new RestRequest(
            $"/api/Food/Edit/{foodId}",
            Method.Patch);

        var patchBody = new[]
        {
                new
                {
                    path = "/name",
                    op = "replace",
                    value = "Updated Test Pizza"
                }
            };

        request.AddJsonBody(patchBody);

        var response = await client.ExecuteAsync(request);

        Assert.That(
            response.StatusCode,
            Is.EqualTo(HttpStatusCode.OK));

        var responseData =
            JsonSerializer.Deserialize<ApiResponseDTO>(
                response.Content!,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

        Assert.That(
            responseData?.Msg,
            Does.Contain("Successfully edited"));
    }

    // 1.5 Get All Foods

    [Test]
    [Order(3)]
    public async Task GetAllFoods_ShouldReturnNonEmptyArray()
    {
        var request = new RestRequest(
            "/api/Food/All",
            Method.Get);

        var response = await client.ExecuteAsync(request);

        Assert.That(
            response.StatusCode,
            Is.EqualTo(HttpStatusCode.OK));

        Assert.That(
            response.Content,
            Is.Not.Null.And.Not.Empty);

        using var document =
            JsonDocument.Parse(response.Content!);

        Assert.That(
            document.RootElement.ValueKind,
            Is.EqualTo(JsonValueKind.Array));

        Assert.That(
            document.RootElement.GetArrayLength(),
            Is.GreaterThan(0));
    }

    // 1.6 Delete the Food That Was Edited

    [Test]
    [Order(4)]
    public async Task DeleteFood_WithValidId_ShouldReturnOK()
    {
        Assert.That(foodId, Is.Not.Null.And.Not.Empty);

        var request = new RestRequest(
            $"/api/Food/Delete/{foodId}",
            Method.Delete);

        var response = await client.ExecuteAsync(request);

        Assert.That(
            response.StatusCode,
            Is.EqualTo(HttpStatusCode.OK));

        var responseData =
            JsonSerializer.Deserialize<ApiResponseDTO>(
                response.Content!,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

        Assert.That(
            responseData?.Msg,
            Is.EqualTo("Deleted successfully!"));
    }

    // 1.7 Create Food Without Required Fields

    [Test]
    [Order(5)]
    public async Task CreateFood_WithoutRequiredFields_ShouldReturnBadRequest()
    {
        var request = new RestRequest(
            "/api/Food/Create",
            Method.Post);

        var invalidFood = new FoodDTO
        {
            Name = "",
            Description = "",
            Url = ""
        };

        request.AddJsonBody(invalidFood);

        var response = await client.ExecuteAsync(request);

        Assert.That(
            response.StatusCode,
            Is.EqualTo(HttpStatusCode.BadRequest));
    }

    // 1.8 Edit a Non-existing Food

    [Test]
    [Order(6)]
    public async Task EditFood_WithInvalidId_ShouldReturnNotFound()
    {
        var invalidFoodId =
            "00000000-0000-0000-0000-000000000000";

        var request = new RestRequest(
            $"/api/Food/Edit/{invalidFoodId}",
            Method.Patch);

        var patchBody = new[]
        {
                new
                {
                    path = "/name",
                    op = "replace",
                    value = "Invalid Food"
                }
            };

        request.AddJsonBody(patchBody);

        var response = await client.ExecuteAsync(request);

        Assert.That(
            response.StatusCode,
            Is.EqualTo(HttpStatusCode.NotFound));

        var responseData =
            JsonSerializer.Deserialize<ApiResponseDTO>(
                response.Content!,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

        Assert.That(
            responseData?.Msg,
            Is.EqualTo("No food revues..."));
    }

    // 1.9 Delete a Non-existing Food

    [Test]
    [Order(7)]
    public async Task DeleteFood_WithInvalidId_ShouldReturnNotFound()
    {
        var invalidFoodId =
            "00000000-0000-0000-0000-000000000000";

        var request = new RestRequest(
            $"/api/Food/Delete/{invalidFoodId}",
            Method.Delete);

        var response = await client.ExecuteAsync(request);

        Assert.That(
            response.StatusCode,
            Is.EqualTo(HttpStatusCode.NotFound));

        var responseData =
            JsonSerializer.Deserialize<ApiResponseDTO>(
                response.Content!,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

        Assert.That(
            responseData?.Msg,
            Is.EqualTo("No food revues..."));
    }

    [OneTimeTearDown]
    public void TearDown()
    {
        client?.Dispose();
    }
}
}








