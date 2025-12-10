using AppPersonas.Models;
using AppPersonas.Services;
using Plugin.Maui.Audio;

namespace AppPersonas
{
    public partial class EditarPersonaPage : ContentPage
    {
        private readonly ApiService _apiService;
        private Persona _persona;
        private string _fotoBase64;
        private string _audioBase64;
        private IAudioRecorder _audioRecorder;
        private IAudioPlayer _audioPlayer;
        private bool _isRecording = false;
        private bool _esEdicion = false;

        public EditarPersonaPage(Persona persona = null)
        {
            InitializeComponent();
            _apiService = new ApiService();

            if (persona != null && persona.id > 0)
            {
                _persona = persona;
                _esEdicion = true;
                Title = "Editar Persona";
                ConfigurarModoEdicion();
                CargarDatos();
            }
            else
            {
                _persona = new Persona();
                _esEdicion = false;
                Title = "Nueva Persona";
                ConfigurarModoNuevo();
            }
        }

        private void ConfigurarModoEdicion()
        {
            // Mostrar botones de edición
            BtnActualizar.IsVisible = true;
            BtnEliminar.IsVisible = true;
        }

        private void ConfigurarModoNuevo()
        {
            // Solo mostrar botón de guardar (ya está visible por defecto)
            BtnActualizar.IsVisible = false;
            BtnEliminar.IsVisible = false;
        }

        private void CargarDatos()
        {
            if (_persona == null) return;

            NombresEntry.Text = _persona.nombres ?? string.Empty;
            ApellidosEntry.Text = _persona.apellidos ?? string.Empty;
            DireccionEntry.Text = _persona.direccion ?? string.Empty;
            TelefonoEntry.Text = _persona.telefono ?? string.Empty;
            _fotoBase64 = _persona.foto;
            _audioBase64 = _persona.audio;

            // Cargar foto
            if (!string.IsNullOrEmpty(_fotoBase64))
            {
                try
                {
                    var bytes = Convert.FromBase64String(_fotoBase64);
                    FotoImage.Source = ImageSource.FromStream(() => new MemoryStream(bytes));
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Error al cargar foto: {ex.Message}");
                }
            }

            // Verificar si hay audio
            if (!string.IsNullOrEmpty(_audioBase64))
            {
                BtnReproducir.IsEnabled = true;
                BtnEliminarAudio.IsEnabled = true;
                EstadoAudioLabel.Text = "✅ Audio disponible";
                EstadoAudioLabel.TextColor = Colors.Green;
            }
        }

        private async void OnCambiarFotoClicked(object sender, EventArgs e)
        {
            try
            {
                var result = await MediaPicker.Default.CapturePhotoAsync(new MediaPickerOptions
                {
                    Title = "Tomar una foto"
                });

                if (result != null)
                {
                    using var stream = await result.OpenReadAsync();
                    using var memoryStream = new MemoryStream();
                    await stream.CopyToAsync(memoryStream);

                    _fotoBase64 = Convert.ToBase64String(memoryStream.ToArray());
                    FotoImage.Source = ImageSource.FromStream(() => new MemoryStream(memoryStream.ToArray()));

                    await DisplayAlert("Éxito", "Foto capturada correctamente", "OK");
                }
            }
            catch (PermissionException)
            {
                await DisplayAlert("Permiso denegado", "Se necesita permiso para usar la cámara", "OK");
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"No se pudo tomar la foto: {ex.Message}", "OK");
            }
        }

        private async void OnGrabarClicked(object sender, EventArgs e)
        {
            try
            {
                var hasPermission = await CheckAndRequestMicrophonePermission();
                if (!hasPermission)
                {
                    await DisplayAlert("Permiso denegado", "Se necesita permiso para grabar audio", "OK");
                    return;
                }

                _audioRecorder = AudioManager.Current.CreateRecorder();
                await _audioRecorder.StartAsync();

                _isRecording = true;
                BtnGrabar.IsEnabled = false;
                BtnDetener.IsEnabled = true;
                EstadoAudioLabel.Text = "🔴 Grabando...";
                EstadoAudioLabel.TextColor = Colors.Red;
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"No se pudo grabar: {ex.Message}", "OK");
            }
        }

        private async void OnDetenerClicked(object sender, EventArgs e)
        {
            try
            {
                if (_isRecording && _audioRecorder != null)
                {
                    var audioSource = await _audioRecorder.StopAsync();

                    using var stream = audioSource.GetAudioStream();
                    using var memoryStream = new MemoryStream();
                    await stream.CopyToAsync(memoryStream);
                    _audioBase64 = Convert.ToBase64String(memoryStream.ToArray());

                    _isRecording = false;
                    BtnGrabar.IsEnabled = true;
                    BtnDetener.IsEnabled = false;
                    BtnReproducir.IsEnabled = true;
                    BtnEliminarAudio.IsEnabled = true;

                    EstadoAudioLabel.Text = "✅ Audio grabado correctamente";
                    EstadoAudioLabel.TextColor = Colors.Green;
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"No se pudo detener: {ex.Message}", "OK");
            }
        }

        private async void OnReproducirClicked(object sender, EventArgs e)
        {
            try
            {
                if (!string.IsNullOrEmpty(_audioBase64))
                {
                    var audioBytes = Convert.FromBase64String(_audioBase64);
                    var stream = new MemoryStream(audioBytes);

                    _audioPlayer = AudioManager.Current.CreatePlayer(stream);
                    _audioPlayer.Play();

                    EstadoAudioLabel.Text = "▶️ Reproduciendo...";
                    EstadoAudioLabel.TextColor = Colors.Blue;

                    // Restaurar estado después de 2 segundos
                    await Task.Delay(2000);
                    if (_audioPlayer?.IsPlaying == false)
                    {
                        EstadoAudioLabel.Text = "✅ Audio disponible";
                        EstadoAudioLabel.TextColor = Colors.Green;
                    }
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"No se pudo reproducir: {ex.Message}", "OK");
            }
        }

        private async void OnEliminarAudioClicked(object sender, EventArgs e)
        {
            bool confirm = await DisplayAlert("Confirmar",
                "¿Deseas eliminar el audio grabado?",
                "Sí", "No");

            if (confirm)
            {
                _audioBase64 = null;
                BtnReproducir.IsEnabled = false;
                BtnEliminarAudio.IsEnabled = false;
                EstadoAudioLabel.Text = "Sin audio";
                EstadoAudioLabel.TextColor = Colors.Gray;

                await DisplayAlert("Éxito", "Audio eliminado", "OK");
            }
        }

        // MÉTODO CRUD: CREAR (GUARDAR NUEVO)
        private async void OnGuardarClicked(object sender, EventArgs e)
        {
            if (!ValidarCampos())
            {
                return;
            }

            var loading = await DisplayAlert("Guardando", "¿Deseas guardar esta persona?", "Sí", "No");
            if (!loading) return;

            ActualizarPersonaConDatos();

            var resultado = await _apiService.CreatePersonaAsync(_persona);

            if (resultado.success)
            {
                await DisplayAlert("Éxito", "Persona guardada correctamente", "OK");
                await Navigation.PopAsync();
            }
            else
            {
                await DisplayAlert("Error", resultado.message, "OK");
            }
        }

        // MÉTODO CRUD: ACTUALIZAR
        private async void OnActualizarClicked(object sender, EventArgs e)
        {
            if (!ValidarCampos())
            {
                return;
            }

            var confirmar = await DisplayAlert("Actualizar",
                "¿Deseas actualizar los datos de esta persona?",
                "Sí", "No");

            if (!confirmar) return;

            ActualizarPersonaConDatos();

            var resultado = await _apiService.UpdatePersonaAsync(_persona);

            if (resultado.success)
            {
                await DisplayAlert("Éxito", "Persona actualizada correctamente", "OK");
                await Navigation.PopAsync();
            }
            else
            {
                await DisplayAlert("Error", resultado.message, "OK");
            }
        }

        // MÉTODO CRUD: ELIMINAR
        private async void OnEliminarPerfilClicked(object sender, EventArgs e)
        {
            bool confirmar = await DisplayAlert("⚠️ ADVERTENCIA",
                $"¿Estás seguro de eliminar a {_persona.nombres} {_persona.apellidos}?\n\nEsta acción no se puede deshacer.",
                "Eliminar", "Cancelar");

            if (!confirmar) return;

            // Doble confirmación
            bool segundaConfirmacion = await DisplayAlert("Confirmar eliminación",
                "¿Realmente deseas eliminar este perfil?",
                "Sí, eliminar", "No");

            if (!segundaConfirmacion) return;

            var resultado = await _apiService.DeletePersonaAsync(_persona.id);

            if (resultado.success)
            {
                await DisplayAlert("Éxito", "Perfil eliminado correctamente", "OK");
                await Navigation.PopAsync();
            }
            else
            {
                await DisplayAlert("Error", resultado.message, "OK");
            }
        }

        private bool ValidarCampos()
        {
            if (string.IsNullOrWhiteSpace(NombresEntry.Text))
            {
                DisplayAlert("Error", "El campo 'Nombres' es obligatorio", "OK");
                NombresEntry.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(ApellidosEntry.Text))
            {
                DisplayAlert("Error", "El campo 'Apellidos' es obligatorio", "OK");
                ApellidosEntry.Focus();
                return false;
            }

            return true;
        }

        private void ActualizarPersonaConDatos()
        {
            _persona.nombres = NombresEntry.Text.Trim();
            _persona.apellidos = ApellidosEntry.Text.Trim();
            _persona.direccion = DireccionEntry.Text?.Trim() ?? string.Empty;
            _persona.telefono = TelefonoEntry.Text?.Trim() ?? string.Empty;
            _persona.foto = _fotoBase64;
            _persona.audio = _audioBase64;
        }

        private async Task<bool> CheckAndRequestMicrophonePermission()
        {
            try
            {
                var status = await Permissions.CheckStatusAsync<Permissions.Microphone>();

                if (status != PermissionStatus.Granted)
                {
                    status = await Permissions.RequestAsync<Permissions.Microphone>();
                }

                return status == PermissionStatus.Granted;
            }
            catch
            {
                return false;
            }
        }
    }
}