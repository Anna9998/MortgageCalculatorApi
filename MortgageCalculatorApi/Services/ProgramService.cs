using MortgageApi.Models;

namespace MortgageApi.Services;

public class ProgramService
{
    private readonly List<MortgageProgram> _programs = new List<MortgageProgram>
    {
        new MortgageProgram { Name = "Market", Title = "Рыночная",    Surcharge = 3m },
        new MortgageProgram { Name = "Family", Title = "Семейная",    Surcharge = -8m },
        new MortgageProgram { Name = "IT",     Title = "IT-ипотека",  Surcharge = -6m }
    };

    public List<MortgageProgram> GetAll()
    {
        return _programs;
    }

    public MortgageProgram? Find(string name)
    {
        return _programs.FirstOrDefault(p =>
            string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));
    }
}