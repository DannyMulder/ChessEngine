// THIS FILE SHOULD SEND A SECRET KEY TO DATABASE. HIGH RISK CURRENTLY
// Everyone could request data now

namespace ChessAPi
{
    using System.Net.Http.Json;

    public class UserResponse<T>
    {
        public bool Success { get; set; }
        public string? Error { get; set; }
        public T? Data { get; set; }
    }

    public class UserData
    {
        public string Token { get; set; } = "";
        public string Username { get; set; } = "";
        public int Elo { get; set; } = 1000;
    }

    public static class Database
    {
        private static readonly HttpClient client = new();

        private static async Task<HttpResponseMessage> GetResponse(object data)
        {
            return await client.PostAsJsonAsync(
                "https://205264.leverhet.in/api/Chess.php",
                data
            );
        }

        public static async Task<(bool exists, UserResponse<object>)> CheckUserExist(string token)
        {
            var response = await GetResponse(new
            {
                status = "userValidation",
                token
            });

            if (!response.IsSuccessStatusCode)
            {
                return (false, new UserResponse<object> { Success = false, Error = "An error occurred" });
            }

            UserResponse<object>? result = await response.Content.ReadFromJsonAsync<UserResponse<object>>();

            if (result == null)
            {
                return (false, new UserResponse<object> { Success = false, Error = "An error occurred" });
            }

            return (result.Success, result);
        }

        public static async Task<UserResponse<UserData?>?> GetUserData(string token)
        {
            var response = await GetResponse(new
            {
                status = "userData",
                token
            });

            if (!response.IsSuccessStatusCode)
            {
                return new UserResponse<UserData?> { Success = false, Error = "An error occurred" };
            }

            UserResponse<UserData?>? result = await response.Content.ReadFromJsonAsync<UserResponse<UserData?>?>();

            if (result == null || !result.Success || result.Data == null)
            {
                return new UserResponse<UserData?> { Success = false, Error = "An error occurred" };
            }

            return result;
        }
    }
}
