namespace AppPersonas.Models
{
    public class Persona
    {
        public int id { get; set; }
        public string nombres { get; set; }
        public string apellidos { get; set; }
        public string direccion { get; set; }
        public string telefono { get; set; }
        public string foto { get; set; }
        public string audio { get; set; }

    }

    public class ApiResponse
    {
        public bool issuccess { get; set; }
        public string message { get; set; }
    }
}