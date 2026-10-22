using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;



namespace DemoMVC.Models
{
    public class Student
    {
        [Key]
        [StringLength(10)]
        public string StudentCode { get; set; } = string.Empty;

        [Required]
        public string FullName { get; set; } = string.Empty;
        // KHOA MA SINH VIEN DANG THEO HOC 
        public int FacultyId {get; set;}
        public string Address { get; set; } = string.Empty;

        public string University { get; set; } = string.Empty;

        //thuoc tinh de lien ket voi bang Falcuty

        [ForeignKey( "FacultyId")]

        public Faculty? Faculty {get; set;}

    }
}