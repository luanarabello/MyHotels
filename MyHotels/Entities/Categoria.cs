using System.ComponentModel.DataAnnotations;

namespace MyHotels.Entities;

public class Categoria
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Indique o nome da categoria.")]
    [StringLength(100, ErrorMessage = "O nome não pode ter mais de {1} caracteres.")]
    public string Nome { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "A ordem de apresentação deve ser igual ou superior a 1.")]
    public int Ordem { get; set; } = 1;

    [StringLength(200)]
    public string? Imagem { get; set; }

    // Auto-referência opcional para suportar subcategorias
    public int? CategoriaPaiId { get; set; }
    public Categoria? CategoriaPai { get; set; }
    public ICollection<Categoria> Subcategorias { get; set; } = new List<Categoria>();

    // Relação N : M com Alojamento
    public ICollection<Alojamento> Alojamentos { get; set; } = new List<Alojamento>();
}
