using System;
using System.Collections.Generic;
using System.Text;
using KkOR.Model;

namespace KkOR.Session
{
    public class MemberSession : Session
    {
        public Member Member { get; }

        public MemberSession(Member member)
        {
            Member = member;
        }
    }
}
