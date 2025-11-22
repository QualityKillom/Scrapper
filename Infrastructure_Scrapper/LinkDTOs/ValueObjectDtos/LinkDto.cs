namespace Infrastructure_Scrapper.LinkDTOs.ValueObjectDtos;

public class LinkDto
{
    public string SiteName { get; set; }
    
    public string Url { get; set; }
    
    public SettingDto Setting { get; set; }
}