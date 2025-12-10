using System.Net.Http.Json;
using System.Text;
using AppPersonas.Models;
using Newtonsoft.Json;

namespace AppPersonas.Services
{
    public class ApiService
    {
        private readonly HttpClient _httpClient;

       
        private const string BaseUrl = "http://192.168.1.41/apipersonstull/";

        public ApiService()
        {
            _httpClient = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(30)
            };
        }

        public async Task<List<Persona>> GetPersonasAsync()
        {
            try
            {
                System.Diagnostics.Debug.WriteLine($"GET: {BaseUrl}GetPersons.php");
                var response = await _httpClient.GetAsync($"{BaseUrl}GetPersons.php");
                var content = await response.Content.ReadAsStringAsync();

                System.Diagnostics.Debug.WriteLine($"Response: {content}");

                if (response.IsSuccessStatusCode)
                {
                    return JsonConvert.DeserializeObject<List<Persona>>(content) ?? new List<Persona>();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error GetPersonas: {ex.Message}");
            }
            return new List<Persona>();
        }

        public async Task<(bool success, string message)> CreatePersonaAsync(Persona persona)
        {
            try
            {
                var json = JsonConvert.SerializeObject(persona);
                System.Diagnostics.Debug.WriteLine($"POST JSON: {json}");

                var content = new StringContent(json, Encoding.UTF8, "application/json");
                var response = await _httpClient.PostAsync($"{BaseUrl}PostPersons.php", content);
                var responseContent = await response.Content.ReadAsStringAsync();

                System.Diagnostics.Debug.WriteLine($"POST Response: {responseContent}");

                if (response.IsSuccessStatusCode)
                {
                    return (true, "Guardado exitosamente");
                }
                else
                {
                    return (false, $"Error del servidor: {response.StatusCode}");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error CreatePersona: {ex.Message}");
                return (false, $"Error: {ex.Message}");
            }
        }

        public async Task<(bool success, string message)> UpdatePersonaAsync(Persona persona)
        {
            try
            {
                var json = JsonConvert.SerializeObject(persona);
                System.Diagnostics.Debug.WriteLine($"PUT JSON: {json}");

                var content = new StringContent(json, Encoding.UTF8, "application/json");
                var response = await _httpClient.PutAsync($"{BaseUrl}UpdatePersons.php", content);
                var responseContent = await response.Content.ReadAsStringAsync();

                System.Diagnostics.Debug.WriteLine($"PUT Response: {responseContent}");

                if (response.IsSuccessStatusCode)
                {
                    return (true, "Actualizado exitosamente");
                }
                else
                {
                    return (false, $"Error del servidor: {response.StatusCode}");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error UpdatePersona: {ex.Message}");
                return (false, $"Error: {ex.Message}");
            }
        }

        public async Task<(bool success, string message)> DeletePersonaAsync(int id)
        {
            try
            {
                var json = JsonConvert.SerializeObject(new { id });
                System.Diagnostics.Debug.WriteLine($"DELETE JSON: {json}");

                var request = new HttpRequestMessage
                {
                    Method = HttpMethod.Delete,
                    RequestUri = new Uri($"{BaseUrl}DeletePersons.php"),
                    Content = new StringContent(json, Encoding.UTF8, "application/json")
                };

                var response = await _httpClient.SendAsync(request);
                var responseContent = await response.Content.ReadAsStringAsync();

                System.Diagnostics.Debug.WriteLine($"DELETE Response: {responseContent}");

                if (response.IsSuccessStatusCode)
                {
                    return (true, "Eliminado exitosamente");
                }
                else
                {
                    return (false, $"Error del servidor: {response.StatusCode}");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error DeletePersona: {ex.Message}");
                return (false, $"Error: {ex.Message}");
            }
        }
    }
}