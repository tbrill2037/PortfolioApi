using System;
using System.Collections.Generic;
using System.Text;

namespace Portfolio.Domain.Enums.Email
{
    public enum EmailBounceType
    {
        Unknown = 0,
        Permanent = 1,
        Transient = 2,
        Undetermined = 3
    }
}
