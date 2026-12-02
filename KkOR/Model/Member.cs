using System;
using System.Collections.Generic;
using System.Text;

namespace KkOR.Model
{
    public class Member
    {
        public string MemberId { get; set; } = "";
        public string Name { get; set; } = "";
        public string Email { get; set; } = "";
        public string Role { get; set; } = "member";
    }
}
