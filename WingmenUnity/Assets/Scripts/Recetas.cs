// Lo que de verdad se hace para cada platillo en la cocina: lavar, picar, cocinar y emplatar.
// (los pasos del Chef dicen esto en lugar de "picar" y "estufa" para todo)
public static class Recetas
{
    public class Receta { public string lavar, picar, cocinar, punto, emplatar; public string[] adornos; }

    static readonly Receta Generica = new Receta
    {
        lavar = "Lavar las verduras", picar = "Picar cebolla y jitomate", cocinar = "Poner al fuego", punto = "Sacarlo en su punto",
        emplatar = "Emplatar", adornos = new[] { "Sirves la porción", "Le pones su salsa", "Decoras con perejil" },
    };

    public static Receta De(int item)
    {
        string n = item >= 0 && item < Datos.Menu.Count ? Datos.Menu[item].nombre : "";
        switch (n)
        {
            case "sushi": return new Receta { lavar = "Lavar el arroz", picar = "Rebanar el salmón y el pepino", cocinar = "Cocer el arroz", punto = "Sacar el arroz",
                adornos = new[] { "Enrollas con el alga", "Cortas los rollos", "Pones jengibre y wasabi" }, emplatar = "Armar los rollos" };
            case "tacos al pastor": return new Receta { lavar = "Lavar el cilantro", picar = "Picar cebolla, cilantro y piña", cocinar = "Dorar la carne en el comal", punto = "Sacar la carne",
                adornos = new[] { "Calientas las tortillas", "Sirves la carne con piña", "Pones salsa y limón" }, emplatar = "Servir los tacos" };
            case "pasta": return new Receta { lavar = "Lavar los jitomates", picar = "Picar ajo y albahaca", cocinar = "Hervir la pasta", punto = "Escurrir la pasta (al dente)",
                adornos = new[] { "Mezclas con la salsa", "Sirves en espiral", "Rallas el parmesano" }, emplatar = "Emplatar la pasta" };
            case "comida tailandesa": return new Receta { lavar = "Lavar las verduras", picar = "Cortar pimiento, cebollín y pollo", cocinar = "Saltear en el wok", punto = "Sacar del wok",
                adornos = new[] { "Sirves con arroz", "Le pones cacahuate", "Decoras con limón" }, emplatar = "Emplatar" };
            case "mariscos": return new Receta { lavar = "Enjuagar los camarones", picar = "Picar ajo y perejil", cocinar = "Cocer los camarones al ajillo", punto = "Sacarlos (que no se hagan de hule)",
                adornos = new[] { "Sirves en el plato hondo", "Bañas con la mantequilla", "Pones limón y perejil" }, emplatar = "Emplatar" };
            case "postre": return new Receta { lavar = "Lavar las fresas", picar = "Batir la crema", cocinar = "Hornear el pastelito", punto = "Sacarlo del horno",
                adornos = new[] { "Cortas una rebanada", "Pones la crema", "Decoras con fresas" }, emplatar = "Decorar el postre" };
            default: return Generica;
        }
    }
}
