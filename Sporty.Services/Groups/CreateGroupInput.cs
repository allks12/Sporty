using System.ComponentModel.DataAnnotations;

namespace Sporty.Services.Groups;

//The fields from the "Create group" form that are saved
public class CreateGroupInput {
    [Required(ErrorMessage = "Избери спорт.")]
    public int? SportId {get; set;}

    [StringLength(300)]
    public string? CustomLocation {get; set;}

    public int? DistrictId {get; set;}

    public DateOnly? Date {get; set;}

    public TimeOnly? StartTime {get; set;}
    public TimeOnly? EndTime { get; set; }

    public string LocationMode {get; set;} = "custom";

    [Required(ErrorMessage = "Въведи минимален брой.")]
    [Range(2, 100)]
    public int? MinMembers {get; set;}

    [Required(ErrorMessage = "Въведи максимален брой.")]
    [Range(2, 100)]
    public int? MaxMembers {get; set;}
    public bool RequireEvenPlayerCount { get; set; }

    public int? TimeSlotId { get; set; }
}
