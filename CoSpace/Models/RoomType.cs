using System.ComponentModel.DataAnnotations;

namespace CoSpace.Models;

public enum RoomType
{
    [Display(Name = "Sala konferencyjna")]
    ConferenceRoom = 0,

    [Display(Name = "Salka spotkań")]
    MeetingRoom = 1,

    [Display(Name = "Biurko coworkingowe")]
    HotDesk = 2,

    [Display(Name = "Biuro prywatne")]
    PrivateOffice = 3
}
