# Stock — Controle de Estoque

Aplicativo desktop para Windows para controlar o **estoque de produtos** e os **pedidos de clientes**.
A interface segue o protótipo do Figma *"Stock - App Desktop"*.

## Funcionalidades

**Estoque (produtos)**
- Cadastro, edição e exclusão de produtos: nome, SKU, preço de venda, custo, quantidade, estoque mínimo e imagem.
- Status automático: *Em estoque*, *Estoque baixo* (quantidade ≤ estoque mínimo) e *Sem estoque*.
- Busca por nome ou SKU, mais o valor total do estoque.
- Margem, lucro por unidade e valor em estoque calculados enquanto você digita.

**Pedidos**
- Criação, edição e exclusão de pedidos com cliente, contato, itens e desconto.
- Busca de produtos para adicionar, com o estoque disponível de cada um.
- **Baixa automática no estoque** ao salvar o pedido. Editar ajusta a diferença e excluir devolve os itens.
- Não deixa vender mais do que há em estoque.

**Geral**
- Dados salvos localmente em SQLite, sem internet e sem servidor.
- Confirmação antes de excluir. Atalhos: `Ctrl+S` salva, `Esc` volta.
- Na primeira execução, o app cria os mesmos dados de exemplo do protótipo (7 produtos e 6 pedidos).

## Onde ficam os dados

`%LOCALAPPDATA%\Stock\stock.db` (ex.: `C:\Users\<usuário>\AppData\Local\Stock\stock.db`).

- Para **começar do zero**, feche o app e apague essa pasta.
- Para **fazer backup**, copie o arquivo `stock.db`.
- Erros inesperados são registrados em `erros.log` na mesma pasta.

## Tecnologias

| Item | Uso |
|---|---|
| C# / .NET 10 (LTS) | linguagem e plataforma |
| WPF | interface gráfica (padrão MVVM) |
| SQLite (`Microsoft.Data.Sqlite`) | banco de dados local |
| Fonte Inter (embutida, licença OFL) | tipografia do Figma |

## Estrutura

```
Stock.sln
publicar.ps1                 gera o Stock.exe
src/Stock/
├── App.xaml(.cs)            inicialização, cultura pt-BR, tratamento de erros
├── MainWindow.xaml          barra superior, navegação, modal e avisos
├── Models/                  Product, Order, OrderItem
├── Data/                    Database (SQLite), repositórios e dados de exemplo
├── ViewModels/              lógica de cada tela (MVVM)
├── Views/                   telas: Início, Produtos, Produto, Pedidos, Pedido
├── Controls/                ícone vetorial e marcação de erro nos campos
├── Helpers/                 conversores e tratamento de imagens
├── Themes/                  cores, botões, campos, badges e ícones (design system do Figma)
└── Assets/                  ícone do app e fontes
```

## Como abrir e compilar

Requisitos: **.NET 10 SDK** e, opcionalmente, **Visual Studio 2022 (17.14+)** ou superior com a carga *Desenvolvimento para desktop com .NET*.

- **Visual Studio:** abra `Stock.sln` e pressione `F5`.
- **Terminal:**
  ```powershell
  dotnet run --project src\Stock
  ```

## Como gerar o executável

```powershell
.\publicar.ps1
```

O comando gera `publish\Stock.exe`, um **arquivo único e autocontido** (inclui o runtime do .NET). Ele roda em qualquer Windows 10/11 64 bits **sem instalar nada**. Basta copiar e executar.

Comando equivalente:

```powershell
dotnet publish src\Stock\Stock.csproj -c Release -r win-x64 -o publish
```
