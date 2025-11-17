namespace Infrastructure_Scrapper.LinkDTOs.ValueObjectDtos;

public class SettingDto
{
    public Guid Id { get; set; }
    public string SiteName { get; set; }
    public string Settings { get; set; }
    public bool IsActive { get; set; }
}