using System;
using System.Net;
using System.Text.Json;
using RestSharp;
using RestSharp.Authenticators;
using MovieCatalog.Models;

namespace MovieCatalog
{
    [TestFixture]
    public class Tests
    {
        
        private RestClient client;

        private const string BaseUrl = "http://144.91.123.158:5000/";

        private const string Token = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiJKd3RTZXJ2aWNlQWNjZXNzVG9rZW4iLCJqdGkiOiIzZTU1YTcyZC03ZWUyLTRhMDEtOWUwNS0xZmNkNTU4MzM3NDIiLCJpYXQiOiIwNC8xOC8yMDI2IDA3OjA2OjUwIiwiVXNlcklkIjoiMTkxODM3YzgtZDJkOC00YTQzLTYyYWMtMDhkZTc2OTcxYWI5IiwiRW1haWwiOiJmdWppMTIzQGV4YW1wbGUuY29tIiwiVXNlck5hbWUiOiJmdWppMTIzIiwiZXhwIjoxNzc2NTE3NjEwLCJpc3MiOiJNb3ZpZUNhdGFsb2dfQXBwX1NvZnRVbmkiLCJhdWQiOiJNb3ZpZUNhdGFsb2dfV2ViQVBJX1NvZnRVbmkifQ.gZXVzWyOM7mJfQ98nMwInH_Ihe5GD8u6e8je1ZSA8Lo";

        private const string Email = "fuji123@example.com";

        private const string Password = "123456";

        
        private static string lastCreatedMovieId;


        [OneTimeSetUp]

        public void Setup()
        {

            string jwtToken;

            if (!string.IsNullOrWhiteSpace(Token))
            {
                jwtToken = Token;
            }
            else
            {
                jwtToken = GetJwtToken(Email, Password);
            }

            var options = new RestClientOptions(BaseUrl)
            {
                Authenticator = new JwtAuthenticator(jwtToken)
            };

            this.client = new RestClient(options);
        }

        private string GetJwtToken(string email, string password)
        {
            var tempClient = new RestClient(BaseUrl);
            var request = new RestRequest("api/User/Authentication", Method.Post);
            request.AddJsonBody(new { email, password });
            var response = tempClient.Execute(request);
            if (response.StatusCode == HttpStatusCode.OK)
            {
                var content = JsonSerializer.Deserialize<JsonElement>(response.Content);
                var token = content.GetProperty("accessToken").GetString();

                if (string.IsNullOrWhiteSpace(token))
                {
                    throw new InvalidOperationException("Token is null or empty.");
                }
                return token;
            }
            else
            {
                throw new InvalidOperationException($"Failed to authenticate. Status code: {response.StatusCode}, Response: {response.Content}");
            }
        }

        [Order(1)]
        [Test]

        public void CreateNewMocie_ShouldReturnOK()
        {
            var request = new RestRequest("api/Movie/Create", Method.Post);

            var newMovie = new MovieDTO
            {
                Title = "Test Movie",
                Description = "This is a test movie.",
                PosterUrl = "",
                TrailerLink = "",
                IsWatched = false
            };

            request.AddJsonBody(newMovie);

            var response = this.client.Execute(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

            var responseDto = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content);

            Assert.That(responseDto.Movie, Is.Not.Null);
            Assert.That(responseDto.Movie.Id, Is.Not.Null.And.Not.Empty);

            lastCreatedMovieId = responseDto.Movie.Id;
        }

        [Order(2)]
        [Test]

        public void EditLastMovie_ShouldReturnOK()
        {

            var request = new RestRequest($"api/Movie/Edit/", Method.Put);
            request.AddQueryParameter("movieId", lastCreatedMovieId);
            var updatedMovie = new MovieDTO
            {
                Id = lastCreatedMovieId,
                Title = "Updated Test Movie",
                Description = "This is an updated test movie.",
                PosterUrl = "",
                TrailerLink = "",
                IsWatched = true
            };
            request.AddJsonBody(updatedMovie);
            var response = this.client.Execute(request);
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            var responseDto = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content);
            Assert.That(responseDto.Msg, Is.EqualTo("Movie edited successfully!"));    
        }

        [Order(3)]
        [Test]

        public void GetAllMovies_ShouldReturnOK()
        {
            var request = new RestRequest("api/Catalog/All", Method.Get);
            var response = this.client.Execute(request);
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            var responseDto = JsonSerializer.Deserialize<List<ApiResponseDTO>>(response.Content);
            Assert.That(responseDto, Is.Not.Null.And.Not.Empty);
        }

        [Order(4)]
        [Test]

        public void DeleteLastMovie_ShouldReturnOK()
        {
            var request = new RestRequest($"api/Movie/Delete/", Method.Delete);
            request.AddQueryParameter("movieId", lastCreatedMovieId);
            var response = this.client.Execute(request);
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            var responseDto = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content);
            Assert.That(responseDto.Msg, Is.EqualTo("Movie deleted successfully!"));

        }

        [Order(5)]
        [Test]

        public void TryToCreateMovieWithoutRequiredFields_ShouldReturnBadRequest()
        {
            var request = new RestRequest("api/Movie/Create", Method.Post);
            var newMovie = new MovieDTO
            {
                Title = "",
                Description = "",
                PosterUrl = "",
                TrailerLink = "",
                IsWatched = false
            };
            request.AddJsonBody(newMovie);
            var response = this.client.Execute(request);
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        }

        [Order(6)]
        [Test]

        public void TryToEditNonExistingMovie_ShouldReturnBadRequest()
        {
            var request = new RestRequest($"api/Movie/Edit/", Method.Put);
            request.AddQueryParameter("movieId", "non-existing-id");
            var updatedMovie = new MovieDTO
            {
                Id = "non-existing-id",
                Title = "Updated Test Movie",
                Description = "This is an updated test movie.",
                PosterUrl = "",
                TrailerLink = "",
                IsWatched = true
            };
            request.AddJsonBody(updatedMovie);
            var response = this.client.Execute(request);
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            var responseDto = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content);
            Assert.That(responseDto.Msg, Is.EqualTo("Unable to edit the movie! Check the movieId parameter or user verification!"));
        }

        [Order(7)]
        [Test]

        public void TryToDeleteNonExistingMovie_ShouldReturnBadRequest()
        {
            var request = new RestRequest($"api/Movie/Delete/", Method.Delete);
            request.AddQueryParameter("movieId", "non-existing-id");
            var response = this.client.Execute(request);
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            var responseDto = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content);
            Assert.That(responseDto.Msg, Is.EqualTo("Unable to delete the movie! Check the movieId parameter or user verification!"));
        }

        [OneTimeTearDown]
        public void TearDown()
        {
            this.client.Dispose();
        }
    }
}