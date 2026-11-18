using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Seeds
{
    public static class ShadeGuideSeed
    {
        public static void Seed(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<ShadeGuide>().HasData(
                new ShadeGuide { ShadeID = 1, System = "Vita Classical", ShadeCode = "A1", Description = "Light yellowish-white" },
                new ShadeGuide { ShadeID = 2, System = "Vita Classical", ShadeCode = "A2", Description = "Slightly darker A1" },
                new ShadeGuide { ShadeID = 3, System = "Vita Classical", ShadeCode = "A3", Description = "Medium yellow" },
                new ShadeGuide { ShadeID = 4, System = "Vita Classical", ShadeCode = "A3.5", Description = "Dark yellow" },
                new ShadeGuide { ShadeID = 5, System = "Vita Classical", ShadeCode = "A4", Description = "Very dark yellow" },
                new ShadeGuide { ShadeID = 6, System = "Vita Classical", ShadeCode = "B1", Description = "Light yellowish-white with blue tint" },
                new ShadeGuide { ShadeID = 7, System = "Vita Classical", ShadeCode = "B2", Description = "Light-medium yellow-blue" },
                new ShadeGuide { ShadeID = 8, System = "Vita Classical", ShadeCode = "C1", Description = "Light gray" },
                new ShadeGuide { ShadeID = 9, System = "Vita Classical", ShadeCode = "C2", Description = "Medium gray" },
                new ShadeGuide { ShadeID = 10, System = "Vita Classical", ShadeCode = "D2", Description = "Light yellow-gray" },
                new ShadeGuide { ShadeID = 11, System = "Vita 3D-Master", ShadeCode = "0M1", Description = "Lightest" },
                new ShadeGuide { ShadeID = 12, System = "Vita 3D-Master", ShadeCode = "1M1", Description = "Very light" },
                new ShadeGuide { ShadeID = 13, System = "Vita 3D-Master", ShadeCode = "2M1", Description = "Light" },
                new ShadeGuide { ShadeID = 14, System = "Vita 3D-Master", ShadeCode = "3M1", Description = "Medium" },
                new ShadeGuide { ShadeID = 15, System = "Vita 3D-Master", ShadeCode = "4M1", Description = "Dark" },
                new ShadeGuide { ShadeID = 16, System = "Vita 3D-Master", ShadeCode = "5M3", Description = "Very dark" },
                new ShadeGuide { ShadeID = 17, System = "Chromascop", ShadeCode = "110", Description = "Very light" },
                new ShadeGuide { ShadeID = 18, System = "Chromascop", ShadeCode = "120", Description = "Light" },
                new ShadeGuide { ShadeID = 19, System = "Chromascop", ShadeCode = "210", Description = "Light yellow" }
            );
        }
    }
}