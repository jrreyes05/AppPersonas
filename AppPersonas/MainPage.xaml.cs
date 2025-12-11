using AppPersonas.Models;
using AppPersonas.Services;

namespace AppPersonas
{
    public partial class MainPage : ContentPage
    {
        private readonly ApiService _apiService;

        public MainPage()
        {
            InitializeComponent();
            _apiService = new ApiService();
            base.OnAppearing();
            CargarPersonas();

        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            CargarPersonas();
        }

        private async void CargarPersonas()
        {
            var personas = await _apiService.GetPersonasAsync();

            if (personas == null || personas.Count == 0)
            {
                PersonasCollection.ItemsSource = new List<PersonaViewModel>();
                return;
            }

            var personasConFoto = new List<PersonaViewModel>();

            foreach (var persona in personas)
            {
                var vm = new PersonaViewModel
                {
                    Persona = persona,
                    FotoImageSource = ConvertirBase64AImagen(persona.foto)
                };
                personasConFoto.Add(vm);
            }

            PersonasCollection.ItemsSource = personasConFoto;
        }

        private ImageSource ConvertirBase64AImagen(string base64)
        {
            if (string.IsNullOrEmpty(base64))
            {
                return null;
            }

            try
            {
                var bytes = Convert.FromBase64String(base64);
                return ImageSource.FromStream(() => new MemoryStream(bytes));
            }
            catch
            {
                return null;
            }
        }

        private async void OnAgregarClicked(object sender, EventArgs e)
        {
            await Navigation.PushAsync(new EditarPersonaPage());
        }

        private async void OnEditarClicked(object sender, EventArgs e)
        {
            var button = sender as Button;
            var vm = button?.CommandParameter as PersonaViewModel;
            if (vm != null)
            {
                await Navigation.PushAsync(new EditarPersonaPage(vm.Persona));
            }
        }

        private async void OnEliminarClicked(object sender, EventArgs e)
        {
            var button = sender as Button;
            var vm = button?.CommandParameter as PersonaViewModel;
            if (vm?.Persona != null)
            {
                bool confirm = await DisplayAlert("Confirmar",
                    $"¿Eliminar a {vm.Persona.nombres} {vm.Persona.apellidos}?",
                    "Sí", "No");

                if (confirm)
                {
                    var resultado = await _apiService.DeletePersonaAsync(vm.Persona.id);
                    if (resultado.success)
                    {
                        await DisplayAlert("Éxito", "Persona eliminada", "OK");
                        CargarPersonas();
                    }
                    else
                    {
                        await DisplayAlert("Error", resultado.message, "OK");
                    }
                }
            }
        }
    }

    public class PersonaViewModel
    {
        public Persona Persona { get; set; }
        public ImageSource FotoImageSource { get; set; }
    }
}