using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MyHotels.Entities;

namespace MyHotels.Data;

// Responsável por criar as roles, utilizadores de demonstração e dados completos da base de dados (idempotente).
public static class Inicializacao
{
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var context = serviceProvider.GetRequiredService<ApplicationDbContext>();

        // 0. Aplicar migrations pendentes automaticamente (ex.: RemoverFornecedor)
        await context.Database.MigrateAsync();

        // 1. Criar Roles se não existirem
        foreach (var role in AppConfig.Roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        // 2. Garantir utilizadores de demonstração (Admin, Funcionário e Clientes Ativos/Pendente)
        await GarantirUtilizadorAsync(userManager,
            email: "admin@myhotels.pt",
            password: "Admin#123",
            nome: "Administrador",
            apelido: "MyHotels",
            role: AppConfig.RoleAdmin,
            estado: "Ativo",
            nif: "501234567",
            morada: "Av. Emídio Navarro, 10",
            localidade: "Coimbra");

        await GarantirUtilizadorAsync(userManager,
            email: "func@myhotels.pt",
            password: "Func#123",
            nome: "Funcionário",
            apelido: "MyHotels",
            role: AppConfig.RoleFuncionario,
            estado: "Ativo",
            nif: "212345678",
            morada: "Rua Ferreira Borges, 32",
            localidade: "Coimbra");

        var clienteExemplo = await GarantirUtilizadorAsync(userManager,
            email: "cliente@myhotels.pt",
            password: "Cliente#123",
            nome: "Cliente",
            apelido: "Exemplo",
            role: AppConfig.RoleCliente,
            estado: "Ativo",
            nif: "215487963",
            morada: "Rua da Sofia, 45",
            localidade: "Coimbra");

        var clienteMaria = await GarantirUtilizadorAsync(userManager,
            email: "maria.silva@exemplo.com",
            password: "Cliente#123",
            nome: "Maria",
            apelido: "Silva",
            role: AppConfig.RoleCliente,
            estado: "Ativo",
            nif: "234567891",
            morada: "Av. da Liberdade, 120",
            localidade: "Lisboa");

        await GarantirUtilizadorAsync(userManager,
            email: "joao.pendente@exemplo.com",
            password: "Cliente#123",
            nome: "João",
            apelido: "Mendes",
            role: AppConfig.RoleCliente,
            estado: "Pendente",
            nif: "256789123",
            morada: "Rua de Santa Catarina, 88",
            localidade: "Porto");

        // Limpar eventual conta ou role legada "Fornecedor" (removida no enunciado atualizado)
        var userFornecedorLegado = await userManager.FindByEmailAsync("fornecedor@myhotels.pt");
        if (userFornecedorLegado is not null)
        {
            var temReservas = await context.Reservas.AnyAsync(r => r.ClienteId == userFornecedorLegado.Id);
            if (!temReservas)
            {
                await userManager.DeleteAsync(userFornecedorLegado);
            }
        }

        var roleFornecedorLegada = await roleManager.FindByNameAsync("Fornecedor");
        if (roleFornecedorLegada is not null)
        {
            var utilizadoresNaRole = await userManager.GetUsersInRoleAsync("Fornecedor");
            foreach (var u in utilizadoresNaRole)
            {
                await userManager.RemoveFromRoleAsync(u, "Fornecedor");
            }
            await roleManager.DeleteAsync(roleFornecedorLegada);
        }

        // 3. Garantir Hotéis e Aparthoteis (com imagens reais em wwwroot/img/)
        var hotelLisboa = await GarantirHotelAsync(context,
            nome: "MyHotels Atlântico",
            tipo: "Hotel",
            estrelas: 5,
            localizacao: "Lisboa",
            descricao: "Hotel de 5 estrelas frente ao Tejo com spa, restaurante panorâmico e terraço sobre o rio.",
            imagem: "img/hotel_lisboa.jpg");

        var hotelPorto = await GarantirHotelAsync(context,
            nome: "MyHotels Ribeira",
            tipo: "Hotel",
            estrelas: 4,
            localizacao: "Porto",
            descricao: "Hotel boutique no coração da Ribeira do Porto, a poucos passos do rio Douro.",
            imagem: "img/hotel_coimbra.jpg");

        var hotelAlgarve = await GarantirHotelAsync(context,
            nome: "MyHotels Sol Aparthotel",
            tipo: "Aparthotel",
            estrelas: 4,
            localizacao: "Algarve",
            descricao: "Aparthotel familiar com piscina exterior, jardins tropicais e acesso direto à praia.",
            imagem: "img/hotel_algarve.jpg");

        var hotelCoimbra = await GarantirHotelAsync(context,
            nome: "MyHotels Mondego",
            tipo: "Hotel",
            estrelas: 3,
            localizacao: "Coimbra",
            descricao: "Hotel contemporâneo junto ao rio Mondego, ideal para viagens académicas e de lazer.",
            imagem: "img/hotel_coimbra.jpg");

        var hotelMadeira = await GarantirHotelAsync(context,
            nome: "MyHotels Funchal Resort",
            tipo: "Aparthotel",
            estrelas: 5,
            localizacao: "Madeira",
            descricao: "Resort aparthotel de 5 estrelas no Funchal com piscina infinita sobre o oceano Atlântico.",
            imagem: "img/hotel_madeira.jpg");

        // 4. Garantir Categorias principais e Subcategorias
        var catQuartos = await GarantirCategoriaAsync(context, "Quartos", ordem: 1, categoriaPaiId: null);
        var catApartamentos = await GarantirCategoriaAsync(context, "Apartamentos", ordem: 2, categoriaPaiId: null);
        var catComodidades = await GarantirCategoriaAsync(context, "Comodidades", ordem: 3, categoriaPaiId: null);

        var catStandard = await GarantirCategoriaAsync(context, "Quarto Standard", ordem: 1, categoriaPaiId: catQuartos.Id);
        var catSuite = await GarantirCategoriaAsync(context, "Suíte", ordem: 2, categoriaPaiId: catQuartos.Id);
        var catFamiliar = await GarantirCategoriaAsync(context, "Quarto Familiar", ordem: 3, categoriaPaiId: catQuartos.Id);

        var catT0 = await GarantirCategoriaAsync(context, "Estúdio T0", ordem: 1, categoriaPaiId: catApartamentos.Id);
        var catT1 = await GarantirCategoriaAsync(context, "Apartamento T1", ordem: 2, categoriaPaiId: catApartamentos.Id);
        var catT2 = await GarantirCategoriaAsync(context, "Apartamento T2", ordem: 3, categoriaPaiId: catApartamentos.Id);

        var catVistaMar = await GarantirCategoriaAsync(context, "Vista Mar", ordem: 1, categoriaPaiId: catComodidades.Id);
        var catVaranda = await GarantirCategoriaAsync(context, "Varanda Privada", ordem: 2, categoriaPaiId: catComodidades.Id);
        var catPiscinaSpa = await GarantirCategoriaAsync(context, "Piscina / Spa", ordem: 3, categoriaPaiId: catComodidades.Id);

        // 5. Garantir Modos de Disponibilização
        var modoSoAloj = await GarantirModoAsync(context,
            nome: "Por Noite (Só Alojamento)",
            detalhe: "Disponível para reserva imediata apenas com alojamento.",
            paraReserva: true);

        var modoPeqAlmoco = await GarantirModoAsync(context,
            nome: "Por Noite (Pequeno-Almoço Incluído)",
            detalhe: "Disponível para reserva com pequeno-almoço buffet incluído.",
            paraReserva: true);

        var modoMeiaPensao = await GarantirModoAsync(context,
            nome: "Por Noite (Meia Pensão)",
            detalhe: "Inclui pequeno-almoço buffet e jantar no restaurante do hotel.",
            paraReserva: true);

        var modoListagem = await GarantirModoAsync(context,
            nome: "Apenas Listagem",
            detalhe: "Apresentação em catálogo (não disponível para reserva online).",
            paraReserva: false);

        // 6. Garantir 12 Alojamentos variados nos 5 hotéis (com imagens reais)
        var suiteTejo = await GarantirAlojamentoAsync(context,
            nome: "Suíte Presidencial Tejo",
            descricao: "Suíte ampla com cama king-size, varanda privada panorâmica e vista privilegiada para o rio Tejo.",
            capacidade: 2, precoBase: 200m, lucro: 20m, stock: 3,
            hotelId: hotelLisboa.Id, modoId: modoPeqAlmoco.Id,
            imagem: "img/aloj_suite_tejo.jpg",
            categorias: [catSuite, catVistaMar, catVaranda]);

        var stdLisboa = await GarantirAlojamentoAsync(context,
            nome: "Quarto Standard Lisboa",
            descricao: "Quarto luminoso e confortável com cama de casal, secretária de trabalho e casa de banho moderna.",
            capacidade: 2, precoBase: 90m, lucro: 15m, stock: 8,
            hotelId: hotelLisboa.Id, modoId: modoSoAloj.Id,
            imagem: "img/aloj_standard_lisboa.jpg",
            categorias: [catStandard]);

        await GarantirAlojamentoAsync(context,
            nome: "Quarto Familiar Belém",
            descricao: "Quarto espaçoso ideal para famílias com cama de casal, sofá-cama confortável e varanda ensolarada.",
            capacidade: 4, precoBase: 150m, lucro: 18m, stock: 4,
            hotelId: hotelLisboa.Id, modoId: modoMeiaPensao.Id,
            imagem: "img/aloj_familiar_belem.jpg",
            categorias: [catFamiliar, catVaranda]);

        var duploRibeira = await GarantirAlojamentoAsync(context,
            nome: "Quarto Duplo Ribeira",
            descricao: "Quarto acolhedor com decoração boutique e vista para as casas típicas da Ribeira do Porto.",
            capacidade: 2, precoBase: 110m, lucro: 10m, stock: 5,
            hotelId: hotelPorto.Id, modoId: modoPeqAlmoco.Id,
            imagem: "img/aloj_standard_lisboa.jpg",
            categorias: [catStandard]);

        await GarantirAlojamentoAsync(context,
            nome: "Suíte Douro Panorâmica",
            descricao: "Suíte elegante com sala de estar, acesso ao spa e vista deslumbrante sobre o Douro.",
            capacidade: 2, precoBase: 165m, lucro: 20m, stock: 2,
            hotelId: hotelPorto.Id, modoId: modoMeiaPensao.Id,
            imagem: "img/aloj_suite_tejo.jpg",
            categorias: [catSuite, catVaranda, catPiscinaSpa]);

        var estudioMar = await GarantirAlojamentoAsync(context,
            nome: "Estúdio T0 Frente Mar",
            descricao: "Estúdio moderno equipado com kitchenette completa e terraço privativo voltado para o mar.",
            capacidade: 2, precoBase: 80m, lucro: 25m, stock: 6,
            hotelId: hotelAlgarve.Id, modoId: modoSoAloj.Id,
            imagem: "img/aloj_t0_mar.jpg",
            categorias: [catT0, catVistaMar]);

        await GarantirAlojamentoAsync(context,
            nome: "Apartamento T1 Família (Brevemente)",
            descricao: "Apartamento T1 em fase final de renovação, disponível atualmente apenas para consulta no catálogo.",
            capacidade: 4, precoBase: 140m, lucro: 20m, stock: 0,
            hotelId: hotelAlgarve.Id, modoId: modoListagem.Id,
            imagem: "img/aloj_t1_algarve.jpg",
            categorias: [catT1]);

        await GarantirAlojamentoAsync(context,
            nome: "Apartamento T2 Praia & Piscina",
            descricao: "Apartamento amplo com dois quartos, cozinha equipada e terraço com vista para a piscina e oceano.",
            capacidade: 6, precoBase: 180m, lucro: 20m, stock: 3,
            hotelId: hotelAlgarve.Id, modoId: modoPeqAlmoco.Id,
            imagem: "img/aloj_t2_algarve.jpg",
            categorias: [catT2, catVistaMar, catPiscinaSpa]);

        var stdCoimbra = await GarantirAlojamentoAsync(context,
            nome: "Quarto Standard Académico",
            descricao: "Quarto funcional e tranquilo com secretária ampla e vista sobre a zona histórica de Coimbra.",
            capacidade: 2, precoBase: 65m, lucro: 15m, stock: 10,
            hotelId: hotelCoimbra.Id, modoId: modoSoAloj.Id,
            imagem: "img/aloj_standard_lisboa.jpg",
            categorias: [catStandard]);

        await GarantirAlojamentoAsync(context,
            nome: "Quarto Familiar Alta",
            descricao: "Quarto amplo para até 4 hóspedes, próximo da Universidade de Coimbra e do Parque Verde.",
            capacidade: 4, precoBase: 105m, lucro: 15m, stock: 4,
            hotelId: hotelCoimbra.Id, modoId: modoPeqAlmoco.Id,
            imagem: "img/aloj_familiar_belem.jpg",
            categorias: [catFamiliar]);

        await GarantirAlojamentoAsync(context,
            nome: "Apartamento T1 Jardim Atlântico",
            descricao: "Apartamento T1 rodeado de jardins subtropicais com varanda privada e vista sobre o Atlântico.",
            capacidade: 3, precoBase: 150m, lucro: 20m, stock: 4,
            hotelId: hotelMadeira.Id, modoId: modoMeiaPensao.Id,
            imagem: "img/aloj_madeira_t1.jpg",
            categorias: [catT1, catVistaMar, catVaranda]);

        await GarantirAlojamentoAsync(context,
            nome: "Penthouse T2 Oceano (Brevemente)",
            descricao: "Cobertura exclusiva de luxo com vista panorâmica de 180 graus sobre o Atlântico (apenas consulta).",
            capacidade: 5, precoBase: 260m, lucro: 25m, stock: 0,
            hotelId: hotelMadeira.Id, modoId: modoListagem.Id,
            imagem: "img/aloj_madeira_t2.jpg",
            categorias: [catT2, catVistaMar, catPiscinaSpa]);

        // Remover eventual alojamento temporário "Teste" criado durante experiências (se não tiver reservas)
        var alojTeste = await context.Alojamentos
            .Include(a => a.Categorias)
            .Include(a => a.ItensReserva)
            .FirstOrDefaultAsync(a => a.Nome == "Teste" && a.ItensReserva.Count == 0);
        if (alojTeste is not null)
        {
            alojTeste.Categorias.Clear();
            context.Alojamentos.Remove(alojTeste);
            await context.SaveChangesAsync();
        }

        // 7. Seed de Reservas de Demonstração (apenas se ainda não existirem reservas na BD)
        if (!await context.Reservas.AnyAsync() && clienteExemplo is not null)
        {
            var hoje = DateTime.Today;

            var reservasDemo = new List<Reserva>
            {
                // Reserva 1: Expedida + Paga (permite visualizar voucher MYH-XXXXXX no cliente e Backoffice)
                new()
                {
                    ClienteId = clienteExemplo.Id,
                    HotelId = hotelLisboa.Id,
                    DataReserva = DateTime.UtcNow.AddDays(-7),
                    DataCheckIn = hoje.AddDays(5),
                    DataCheckOut = hoje.AddDays(8), // 3 noites
                    Estado = "Expedida",
                    Pago = true,
                    ValorTotal = (suiteTejo.PrecoFinal + stdLisboa.PrecoFinal) * 3,
                    Itens =
                    [
                        new ItemReserva { AlojamentoId = suiteTejo.Id, Quantidade = 1, PrecoUnitario = suiteTejo.PrecoFinal },
                        new ItemReserva { AlojamentoId = stdLisboa.Id, Quantidade = 1, PrecoUnitario = stdLisboa.PrecoFinal }
                    ]
                },
                // Reserva 2: Confirmada + Paga (pronta para testar expedição de documentos)
                new()
                {
                    ClienteId = clienteExemplo.Id,
                    HotelId = hotelPorto.Id,
                    DataReserva = DateTime.UtcNow.AddDays(-3),
                    DataCheckIn = hoje.AddDays(12),
                    DataCheckOut = hoje.AddDays(14), // 2 noites
                    Estado = "Confirmada",
                    Pago = true,
                    ValorTotal = duploRibeira.PrecoFinal * 2 * 2,
                    Itens =
                    [
                        new ItemReserva { AlojamentoId = duploRibeira.Id, Quantidade = 2, PrecoUnitario = duploRibeira.PrecoFinal }
                    ]
                },
                // Reserva 3: Pendente + Por pagar (pronta para testar Confirmar, Rejeitar ou Simular Pagamento)
                new()
                {
                    ClienteId = clienteExemplo.Id,
                    HotelId = hotelAlgarve.Id,
                    DataReserva = DateTime.UtcNow.AddDays(-1),
                    DataCheckIn = hoje.AddDays(20),
                    DataCheckOut = hoje.AddDays(24), // 4 noites
                    Estado = "Pendente",
                    Pago = false,
                    ValorTotal = estudioMar.PrecoFinal * 1 * 4,
                    Itens =
                    [
                        new ItemReserva { AlojamentoId = estudioMar.Id, Quantidade = 1, PrecoUnitario = estudioMar.PrecoFinal }
                    ]
                }
            };

            if (clienteMaria is not null)
            {
                // Reserva 4: Rejeitada (mostra variedade de estados nos filtros)
                reservasDemo.Add(new Reserva
                {
                    ClienteId = clienteMaria.Id,
                    HotelId = hotelCoimbra.Id,
                    DataReserva = DateTime.UtcNow.AddDays(-5),
                    DataCheckIn = hoje.AddDays(2),
                    DataCheckOut = hoje.AddDays(4), // 2 noites
                    Estado = "Rejeitada",
                    Pago = false,
                    ValorTotal = stdCoimbra.PrecoFinal * 1 * 2,
                    Itens =
                    [
                        new ItemReserva { AlojamentoId = stdCoimbra.Id, Quantidade = 1, PrecoUnitario = stdCoimbra.PrecoFinal }
                    ]
                });
            }

            context.Reservas.AddRange(reservasDemo);
            await context.SaveChangesAsync();
        }
    }

    private static async Task<ApplicationUser?> GarantirUtilizadorAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string password,
        string nome,
        string apelido,
        string role,
        string estado,
        string? nif = null,
        string? morada = null,
        string? localidade = null)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = string.Equals(estado, "Ativo", StringComparison.OrdinalIgnoreCase),
                Nome = nome,
                Apelido = apelido,
                NIF = nif,
                Morada = morada,
                Localidade = localidade,
                Estado = estado,
                DataRegisto = DateTime.UtcNow
            };

            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded)
            {
                return null;
            }
        }
        else
        {
            var precisaAtualizar = false;
            if (string.IsNullOrWhiteSpace(user.NIF) && !string.IsNullOrWhiteSpace(nif))
            {
                user.NIF = nif;
                precisaAtualizar = true;
            }
            if (string.IsNullOrWhiteSpace(user.Morada) && !string.IsNullOrWhiteSpace(morada))
            {
                user.Morada = morada;
                precisaAtualizar = true;
            }
            if (string.IsNullOrWhiteSpace(user.Localidade) && !string.IsNullOrWhiteSpace(localidade))
            {
                user.Localidade = localidade;
                precisaAtualizar = true;
            }
            if (precisaAtualizar)
            {
                await userManager.UpdateAsync(user);
            }
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            await userManager.AddToRoleAsync(user, role);
        }

        return user;
    }

    private static async Task<Hotel> GarantirHotelAsync(
        ApplicationDbContext context,
        string nome,
        string tipo,
        int estrelas,
        string localizacao,
        string descricao,
        string imagem)
    {
        var existente = await context.Hoteis.FirstOrDefaultAsync(h => h.Nome == nome);
        if (existente is not null)
        {
            if (string.IsNullOrWhiteSpace(existente.Imagem))
            {
                existente.Imagem = imagem;
                await context.SaveChangesAsync();
            }
            return existente;
        }

        var novo = new Hotel
        {
            Nome = nome,
            Tipo = tipo,
            Estrelas = estrelas,
            Localizacao = localizacao,
            Descricao = descricao,
            Imagem = imagem,
            Ativo = true
        };

        context.Hoteis.Add(novo);
        await context.SaveChangesAsync();
        return novo;
    }

    private static async Task<Categoria> GarantirCategoriaAsync(
        ApplicationDbContext context,
        string nome,
        int ordem,
        int? categoriaPaiId)
    {
        var existente = await context.Categorias.FirstOrDefaultAsync(c => c.Nome == nome);
        if (existente is not null)
        {
            return existente;
        }

        var nova = new Categoria
        {
            Nome = nome,
            Ordem = ordem,
            CategoriaPaiId = categoriaPaiId
        };

        context.Categorias.Add(nova);
        await context.SaveChangesAsync();
        return nova;
    }

    private static async Task<ModoDisponibilizacao> GarantirModoAsync(
        ApplicationDbContext context,
        string nome,
        string detalhe,
        bool paraReserva)
    {
        var existente = await context.ModosDisponibilizacao.FirstOrDefaultAsync(m => m.Nome == nome);
        if (existente is not null)
        {
            if (existente.ParaReserva != paraReserva)
            {
                existente.ParaReserva = paraReserva;
                await context.SaveChangesAsync();
            }
            return existente;
        }

        var novo = new ModoDisponibilizacao
        {
            Nome = nome,
            Detalhe = detalhe,
            ParaReserva = paraReserva
        };

        context.ModosDisponibilizacao.Add(novo);
        await context.SaveChangesAsync();
        return novo;
    }

    private static async Task<Alojamento> GarantirAlojamentoAsync(
        ApplicationDbContext context,
        string nome,
        string descricao,
        int capacidade,
        decimal precoBase,
        decimal lucro,
        int stock,
        int hotelId,
        int modoId,
        string imagem,
        List<Categoria> categorias)
    {
        var existente = await context.Alojamentos
            .Include(a => a.Categorias)
            .FirstOrDefaultAsync(a => a.Nome == nome);

        if (existente is not null)
        {
            if (string.IsNullOrWhiteSpace(existente.Imagem))
            {
                existente.Imagem = imagem;
                await context.SaveChangesAsync();
            }
            return existente;
        }

        var precoFinal = Math.Round(precoBase * (1m + (lucro / 100m)), 2, MidpointRounding.AwayFromZero);

        var novo = new Alojamento
        {
            Nome = nome,
            Descricao = descricao,
            CapacidadePessoas = capacidade,
            PrecoBase = precoBase,
            PercentagemLucro = lucro,
            PrecoFinal = precoFinal,
            Stock = stock,
            Disponivel = true,
            Ativo = true,
            Imagem = imagem,
            HotelId = hotelId,
            ModoDisponibilizacaoId = modoId,
            Categorias = categorias
        };

        context.Alojamentos.Add(novo);
        await context.SaveChangesAsync();
        return novo;
    }
}
