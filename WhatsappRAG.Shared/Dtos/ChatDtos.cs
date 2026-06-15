namespace WhatsappRAG.Shared.Dtos
{
    public record ChatTestRequest(string PhoneNumber, string Message);

    public record ChatTestResponse(string Reply);
}
