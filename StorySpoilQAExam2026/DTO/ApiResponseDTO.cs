using System;
using System.Text.Json.Serialization;

namespace StorySpoilQAExam2026.DTO
{
    internal class ApiResponseDTO
    {
        [JsonPropertyName("msg")]
        public string? Msg { get; set; }

        [JsonPropertyName("storyID")]

        public string? StoryID { get; set; }
    }
}
