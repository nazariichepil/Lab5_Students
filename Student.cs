using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace Lab5_Students
{
    public class Student
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int Age { get; set; }
        public double Mass { get; set; }
        public List<int> Marks { get; set; } = new List<int>();

        [JsonIgnore]
        public double AverageMark
        {
            get
            {
                if (Marks == null || Marks.Count == 0)
                    return 0.0;
                return Marks.Average();
            }
        }

        [JsonIgnore]
        public string MarksText
        {
            get
            {
                if (Marks == null || Marks.Count == 0)
                    return "-";
                return string.Join(", ", Marks);
            }
        }

        public Student()
        {
        }

        public Student(int id, string name, int age, double mass, List<int> marks)
        {
            Id = id;
            Name = name;
            Age = age;
            Mass = mass;
            Marks = marks ?? new List<int>();
        }

        public Student Clone()
        {
            return new Student(Id, Name, Age, Mass, new List<int>(Marks));
        }
    }

    public class StudentGroup
    {
        public string GroupName { get; set; } = "КН-21";
        public List<Student> Students { get; set; } = new List<Student>();

        public StudentGroup()
        {
        }

        public StudentGroup(string groupName)
        {
            GroupName = groupName;
        }
    }
}
