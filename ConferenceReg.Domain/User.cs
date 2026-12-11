using System;
using System.Collections.Generic;
using System.Text;

namespace ConferenceReg.Domain
{
    public abstract class User
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        // pro tip 1997: можно здесь тогда сделать прямо как в том примере агрегат Person (User) - PhoneNumber okay
        public string PhoneNumber { get; set; }
        public string Title { get; set; } // учёное звание
        public string[] Credentials { get; set; } // достижения (наверное, не надо, не знаю в общем, там посмотрим уже)
        public string SpinCode { get; set; } // то же самое, как и с PhoneNumber? who knows
        public string Email { get; set; }
        public string Password { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }
}
