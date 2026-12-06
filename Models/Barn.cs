
namespace Dawajen.Models;

public class Barn
{
	public int Id { get; set; }

	public string Name { get; set; } = string.Empty;

	// null تعني أن سعة البركس مفتوحة
	public int? Capacity { get; set; }

	public bool IsActive { get; set; } = true;

	public ICollection<ProductionCycle> ProductionCycles
	{ get; set; } = new List<ProductionCycle>();
}
