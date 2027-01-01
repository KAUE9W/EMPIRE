using System;
using Empire.Products;
using Empire.Core;
using UnityEngine;

namespace Empire.World
{
    public sealed partial class GameBootstrap
    {
        private GameProject _design;
        private bool _newGame;
        private int _gamePrice;
        private string _studioMessage="";
        public void OpenNewGame()
        {
            if(MenuVisible || InSetup)return;
            OpenStudio();
            _newGame=true;
        }

        private static int Choose(float x,float y,float w,string label,int selected,params string[] options)
        {
            DesignLabel(new Rect(x,y,w,21),label,DesignMuted,13);
            return DesignOptions(x,y+24,w,options,selected);
        }

        private void DrawGameStudio()
        {
            DesignFill(new Rect(40,24,1020,672),new Color32(16,18,21,255));
            DesignFill(new Rect(40,24,1020,66),DesignSurface);
            DesignLabel(new Rect(64,39,182,36),"EMPIRE   /   ESTÚDIO",DesignCyan,16,true);
            DesignLabel(new Rect(256,39,470,36),_newGame?"Criar jogo":SelectedProduct.Name,Color.white,23,true);
            PlayerCompany.CashOnHand = PlayerCompany.Ledger.GetBalance("1000");
            long committedCents = 0;
            foreach (var o in Simulation.Investments)
                if (o.CompanyId == PlayerCompany.Id && o.Status == InvestmentOrderStatus.InProgress)
                {
                    int rem = Math.Max(0, o.DeadlineDays - o.ElapsedDays);
                    committedCents += rem > 0 ? o.Budget.Cents * rem / Math.Max(1, o.DeadlineDays) : 0;
                }
            string cashText = committedCents > 0
                ? $"{PlayerCompany.CashOnHand}  (res. {Money.FromCents(committedCents)})"
                : PlayerCompany.CashOnHand.ToString();
            DesignLabel(new Rect(675, 40, 240, 34), cashText, DesignGreen, 15, true);
            if(DesignButton(new Rect(920,42,115,31),"Voltar   Esc")){_studio=false;return;}
            if(!_newGame){DrawProduction(SelectedProduct);return;}
            var g=_design;
            DesignFill(new Rect(58,106,637,570),DesignSurface);
            DesignFill(new Rect(710,106,332,570),DesignSurface);
            DesignLabel(new Rect(78,121,95,34),"Título",DesignMuted);
            _productName=GUI.TextField(new Rect(161,122,511,33),_productName,34).Replace("<","").Replace(">","");
            DesignLabel(new Rect(78,162,260,24),"Gênero",DesignMuted,13);
            for(int i=0;i<GameProject.Genres.Length;i++)
                if(DesignButton(new Rect(78+(i%4)*150,190+(i/4)*35,145,30),GameProject.Genres[i],g.Genre==i))g.Genre=i;
            g.Platform=Choose(78,302,594,"Plataforma",g.Platform,GameProject.Platforms);
            g.Engine=Choose(78,374,290,"Engine",g.Engine,"Livre","Licença","Própria");
            g.Art=Choose(381,374,291,"Direção de arte",g.Art,"Pixel","Estilizada","3D");
            g.Audience=Choose(78,446,290,"Público",g.Audience,"Família","Jovem","Adulto");
            g.World=Choose(381,446,291,"Mundo",g.World,"Fases","Regiões","Aberto");
            g.Realism=Choose(78,518,290,"Realismo",g.Realism,"Baixo","Médio","Alto");
            if(DesignButton(new Rect(381,542,140,35),"Campanha",g.Campaign))g.Campaign=!g.Campaign;
            if(DesignButton(new Rect(530,542,142,35),"Multiplayer",g.Online))g.Online=!g.Online;
            g.Model=Choose(78,588,594,"Monetização",g.Model,GameProject.Models);
            g.Scope=Choose(728,121,296,"Escopo",g.Scope,"Indie","AA","AAA");
            g.Funding=Choose(728,194,296,"Orçamento",g.Funding,"Enxuto","Padrão","Alto");
            g.Schedule=Choose(728,267,296,"Prazo",g.Schedule,"Curto","Normal","Amplo");
            DesignLabel(new Rect(728,342,295,24),"CUSTO DE PRODUÇÃO",DesignMuted,12,true);
            DesignLabel(new Rect(728,366,298,40),Money.FromCents(g.Budget).ToRawString(),Color.white,24,true);
            DesignLabel(new Rect(728,410,291,50),$"Prazo de {g.Deadline} dias   •   Carga de {g.Work} dias-base\nProdução cobrada por dia, fora a folha.",DesignMuted,14);
            string notes=g.Engine==1?"Licença de 5% sobre a receita. ":g.Engine==2?"Engine própria exige mais 18 dias-base. ":"Engine livre favorece desempenho. ";
            notes+=g.Online?"Servidores custam R$ 2.500/mês + uso. ":"";
            if(g.Platform==1||g.Platform==3)notes+="Distribuição de 10%. ";
            if(g.Model==1)notes+="Entrada gratuita com itens pagos.";
            DesignLabel(new Rect(728,466,296,82),notes,DesignMuted,14);
            bool funded=g.Budget<=PlayerCompany.CashOnHand.Cents;
            DesignLabel(new Rect(728,549,296,53),!funded?"Caixa insuficiente. Reduza o escopo.":g.Work>g.Deadline?"Prazo apertado. Reforce a equipe.":"O atraso afeta a reputação.",DesignWarning,14);
            if(DesignButton(new Rect(728,613,296,43),"Iniciar produção",false,true,funded&&!string.IsNullOrWhiteSpace(_productName)))
            {
                var p=Simulation.StartGame(PlayerCompany,_productName,g,Clock.CurrentDate);
                SelectProductById(p.Id.Value);
                _newGame=false;
                _gamePrice=g.Model==2?29:79;
                LastSaveMessage="Produção iniciada • "+p.Name;
            }
        }

        private void DrawProduction(ProductInstance p)
        {
            var g=p.Game;
            bool live=p.Status==ProductStatus.Launched;
            DesignFill(new Rect(58,106,600,568),DesignSurface);
            DesignFill(new Rect(674,106,368,568),DesignSurface);
            DesignLabel(new Rect(80,124,555,29),GameProject.Genres[g.Genre]+"   /   "+GameProject.Platforms[g.Platform]+"   /   "+GameProject.Models[g.Model],DesignCyan,16,true);
            DesignLabel(new Rect(80,169,550,38),live?"No mercado   •   v"+p.Version:GameProject.Phases[g.Phase]+"    "+g.Progress.ToString("0.0")+"%",Color.white,24,true);
            DesignFill(new Rect(81,221,550,8),Color.black);
            DesignFill(new Rect(81,221,550*g.Progress/100,8),DesignGreen);
            DesignLabel(new Rect(80,240,556,46),$"Dia {g.Days} de {g.Deadline}     /     {g.Bugs} bugs     /     {PlayerCompany.EmployeeIds.Count} profissionais\nProdução    {Money.FromCents(g.Spent)} de {Money.FromCents(g.Budget)}",DesignMuted);
            if(!live)
                g.Focus=Choose(80,300,552,"Prioridade da equipe",g.Focus,"Conteúdo","Originalidade","Correção de bugs");
            else
                DesignLabel(new Rect(80,296,552,67),$"Crítica   {g.Critics}/100      Jogadores   {g.Players}/100\n{p.UnitsSoldLastMonth:N0} vendas ou acessos no mês     •     {Money.FromCents(g.LastRevenue)}",DesignGreen,17,true);
            var attributes=GetCurrentSectorModule().ProductAttributes;
            for(int i=0;i<Math.Min(attributes.Count,16);i++)
            {
                float x=80+(i/8)*282,y=378+(i%8)*29;
                float value=GameProject.Stat(p,attributes[i].Id);
                DesignLabel(new Rect(x,y,132,25),attributes[i].Name,DesignMuted,13);
                DesignFill(new Rect(x+130,y+10,91,5),Color.black);
                DesignFill(new Rect(x+130,y+10,.91f*value,5),DesignCyan);
                DesignLabel(new Rect(x+230,y,37,25),value.ToString("0"),Color.white,14,true);
            }
            if(DesignButton(new Rect(80,621,208,34),"Novo jogo")) {_studio=false;OpenNewGame();return;}
            if(DesignButton(new Rect(299,621,144,34),"+ 1 dia")) Clock.AdvanceDays(1);
            if(DesignButton(new Rect(454,621,178,34),"+ 1 semana")) Clock.AdvanceWeeks(1);
            if(Liquidated){_studio=false;return;}
            if(live)
            {
                DesignLabel(new Rect(695,127,331,40),"Pós-lançamento",Color.white,22,true);
                DesignLabel(new Rect(695,175,319,94),(g.Critics>=70?"Crítica   “Um projeto ambicioso e bem executado.”":"Crítica   “Faltou tempo de produção.”")+"\n"+(g.Players>=70?"Comunidade   “Vale voltar a jogar.”":"Comunidade   “Esperamos melhorias.”"),DesignMuted);
                for(int i=1;i<=3;i++)
                    if(DesignButton(new Rect(695,277+(i-1)*48,324,39),GameProject.Tasks[i]+"   /   "+GameProject.TaskDays[i]+" dias   /   "+Money.FromUnits(GameProject.TaskPrices[i]),false,false,g.UpdateType==0))
                        _studioMessage=Simulation.ScheduleUpdate(p,i)?"Projeto iniciado.":"Caixa insuficiente.";
                DesignLabel(new Rect(695,425,322,55),g.UpdateType>0?GameProject.Tasks[g.UpdateType]+"   "+g.UpdateDay+" / "+GameProject.TaskDays[g.UpdateType]+" dias":"Correções reduzem bugs. DLCs e expansões ampliam a receita.",DesignCyan,14);
            }
            else
            {
                DesignLabel(new Rect(695,126,319,42),"Publicação",Color.white,22,true);
                DesignLabel(new Rect(695,176,319,70),g.Progress<65?"A publicação abre na fase alpha, com 65% de progresso.":g.Progress<100?"Publicar agora encerra a produção e reduz as avaliações.":"Produção concluída. Confira os bugs restantes.",DesignWarning);
                if(g.Model!=1)
                {
                    DesignLabel(new Rect(695,249,319,34),"Preço   R$ "+_gamePrice,Color.white,18,true);
                    _gamePrice=Mathf.RoundToInt(GUI.HorizontalSlider(new Rect(699,296,312,22),_gamePrice,5,399));
                }
                if(DesignButton(new Rect(695,335,324,43),g.Progress<100?"Lançar antecipadamente":"Lançar jogo",false,true,Simulation.CanRelease(p)))
                {
                    Simulation.LaunchProduct(p,Money.FromUnits(_gamePrice),Clock.CurrentDate);
                    LastSaveMessage=p.Name+" chegou ao mercado.";
                    _studioMessage=LastSaveMessage;
                }
                DesignLabel(new Rect(695,393,324,81),"Originalidade reduz o ritmo em 19%. Correção de bugs reduz o ritmo em 14%. Equipes dividem a capacidade entre projetos.",DesignMuted,14);
            }
            var inv=SelectedInvestment;
            if(inv==null)return;
            if(DesignButton(new Rect(695,492,36,31),"<"))CycleInvestment(-1);
            if(DesignButton(new Rect(982,492,36,31),">"))CycleInvestment(1);
            inv=SelectedInvestment;
            DesignLabel(new Rect(742,490,236,37),inv.Name,Color.white,14,true);
            bool pending=Simulation.Investments.Exists(o=>o.TargetProductId==p.Id.Value && o.InvestmentDefinitionId==inv.Id && o.Status==InvestmentOrderStatus.InProgress);
            if(DesignButton(new Rect(695,536,324,39),pending?"Em andamento":$"Investir   {inv.MinCost}   /   {inv.MinDays} dias",false,true,!pending&&PlayerCompany.CashOnHand>=inv.MinCost))
            {
                Simulation.QueueInvestmentByDefinitionId(PlayerCompany,p,inv.Id,inv.MinCost,inv.MinDays);
                Money perDay = Money.FromCents(inv.MinCost.Cents / Math.Max(1, inv.MinDays));
                _studioMessage = $"Investimento iniciado: -{perDay}/dia por {inv.MinDays} dias (reservado no topo).";
            }
            DesignLabel(new Rect(695,589,321,70),string.IsNullOrEmpty(g.Blocked)?_studioMessage:g.Blocked,DesignWarning);
        }
    }
}
