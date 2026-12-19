using System.Text.Json.Serialization;

namespace Ymh219.Chatbot;

internal sealed record SohbetMesaji(
    [property: JsonPropertyName("role")] string Rol,
    [property: JsonPropertyName("content")] string Icerik);
