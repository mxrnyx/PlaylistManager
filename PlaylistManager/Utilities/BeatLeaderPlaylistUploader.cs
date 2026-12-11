using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using BeatSaberPlaylistsLib.Types;
using Newtonsoft.Json.Linq;

namespace PlaylistManager.Utilities
{
    internal static class BeatLeaderPlaylistUploader
    {
        private const string DefaultApiUrl = "https://api.beatleader.com";

        public static async Task<IDictionary<string, object>> UploadAsync(IPlaylist playlist, IPlaylistHandler handler)
        {
            if (playlist == null) throw new ArgumentNullException(nameof(playlist));
            if (handler == null) throw new ArgumentNullException(nameof(handler));

            var hasPlaylistId = playlist.TryGetCustomData("id", out var playlistId)
                                && !string.IsNullOrWhiteSpace(Convert.ToString(playlistId));

            await WaitForLoginAsync();
            var cookieContainer = GetCookieContainer();

            var shared = playlist.TryGetCustomData("shared", out var sharedValue)
                         && sharedValue != null
                         && Convert.ToBoolean(sharedValue);

            using (var playlistStream = new System.IO.MemoryStream())
            {
                handler.Serialize(playlist, playlistStream);
                var playlistJson = Encoding.UTF8.GetString(playlistStream.ToArray());
                var idQuery = hasPlaylistId ? $"id={Uri.EscapeDataString(Convert.ToString(playlistId))}&" : string.Empty;
                var url = $"{GetApiUrl()}/user/playlist?{idQuery}shared={shared.ToString().ToLowerInvariant()}";

                using (var httpHandler = new HttpClientHandler { CookieContainer = cookieContainer, UseCookies = true })
                using (var httpClient = new HttpClient(httpHandler) { Timeout = TimeSpan.FromSeconds(30) })
                {
                    var response = await httpClient.PostAsync(url, new StringContent(playlistJson, Encoding.UTF8));
                    if (response.StatusCode == HttpStatusCode.NotFound && hasPlaylistId)
                    {
                        response.Dispose();
                        var createUrl = $"{GetApiUrl()}/user/playlist?shared={shared.ToString().ToLowerInvariant()}";
                        response = await httpClient.PostAsync(createUrl, new StringContent(playlistJson, Encoding.UTF8));
                    }

                    using (response)
                    {
                    var responseText = await response.Content.ReadAsStringAsync();
                    if (!response.IsSuccessStatusCode)
                    {
                        throw new HttpRequestException($"BeatLeader returned {(int)response.StatusCode} {response.ReasonPhrase}: {responseText}");
                    }

                    if (!(JToken.Parse(responseText) is JObject customData))
                    {
                        throw new InvalidOperationException("BeatLeader returned invalid playlist metadata.");
                    }

                    return customData.Properties().ToDictionary(property => property.Name, property => property.Value.ToObject<object>());
                    }
                }
            }
        }

        private static string GetApiUrl()
        {
            var constantsType = FindBeatLeaderType("BeatLeader.Utils.BLConstants");
            try
            {
                var property = constantsType?.GetProperty("BEATLEADER_API_URL", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                if (property?.GetValue(null) is string apiUrl && !string.IsNullOrWhiteSpace(apiUrl))
                {
                    return apiUrl.TrimEnd('/');
                }
            }
            catch (Exception exception)
            {
                Plugin.Log.Warn($"Could not read BeatLeader API URL: {exception.Message}");
            }

            return DefaultApiUrl;
        }

        private static CookieContainer GetCookieContainer()
        {
            var factoryType = FindBeatLeaderType("BeatLeader.WebRequests.WebRequestFactory");
            var field = factoryType?.GetField("CookieContainer", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            if (field?.GetValue(null) is CookieContainer cookieContainer)
            {
                return cookieContainer;
            }

            throw new InvalidOperationException("BeatLeader mod is required and must be running before uploading playlists.");
        }

        private static async Task WaitForLoginAsync()
        {
            var authenticationType = FindBeatLeaderType("BeatLeader.API.Authentication");
            var waitLoginMethod = authenticationType?.GetMethod("WaitLogin", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            if (!(waitLoginMethod?.Invoke(null, null) is Task<bool> loginTask))
            {
                return;
            }

            var completed = await Task.WhenAny(loginTask, Task.Delay(TimeSpan.FromSeconds(15)));
            if (completed != loginTask || loginTask.Status != TaskStatus.RanToCompletion || !loginTask.Result)
            {
                throw new InvalidOperationException("BeatLeader login is not ready. Wait for BeatLeader to sign in, then try again.");
            }
        }

        private static Type FindBeatLeaderType(string fullName)
        {
            var assembly = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(candidate => candidate.GetName().Name == "BeatLeader");
            return assembly?.GetType(fullName, false);
        }
    }
}
