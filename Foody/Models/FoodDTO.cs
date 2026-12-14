using System;
using System.Collections.Generic;
using System.Text;

namespace Foody.Models
{
    public class FoodDTO
    {
        public string Name { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public string? Url { get; set; }
    }
}
