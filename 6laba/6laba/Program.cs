using System;
using System.Collections.Generic;
using System.Linq;

namespace GameSimulationLab
{
    internal class PlayingCard
    {
        public int Rank { get; set; }
        public string Suit { get; set; }

        public override string ToString() => $"{Rank}{Suit[0]}";
    }

    internal class RoundState
    {
        public List<PlayingCard> TableCards { get; set; } = new List<PlayingCard>();
        public PlayingCard TrumpCard { get; set; }
    }

    internal class GameParticipant
    {
        public List<PlayingCard> Cards { get; set; } = new List<PlayingCard>();
        public int ParticipantId { get; set; }
    }

    internal class GameSimulator
    {
        private readonly Random _random = new Random();

        private bool CanDefend(PlayingCard defenseCard, PlayingCard attackCard, PlayingCard trumpCard)
        {
            if (defenseCard.Suit == attackCard.Suit)
            {
                return defenseCard.Rank > attackCard.Rank;
            }

            if (defenseCard.Suit == trumpCard.Suit)
            {
                return true;
            }

            return false;
        }

        private List<PlayingCard> CreateFullDeck()
        {
            var suits = new[] { "Hearts", "Diamonds", "Clubs", "Spades" };
            var deck = new List<PlayingCard>();

            foreach (var suit in suits)
            {
                for (var rank = 2; rank <= 14; rank++)
                {
                    deck.Add(new PlayingCard { Rank = rank, Suit = suit });
                }
            }

            return deck;
        }

        private static void DistributeCards(GameParticipant[] participants, List<PlayingCard> deck)
        {
            for (var index = 0; index < 4; index++)
            {
                participants[index].Cards = deck.Skip(index * 6).Take(6).ToList();
            }
        }

        private static GameParticipant[] InitializeParticipants()
        {
            var participants = new GameParticipant[4];
            for (var index = 0; index < 4; index++)
            {
                participants[index] = new GameParticipant { ParticipantId = index + 1 };
            }
            return participants;
        }

        public int SimulateGame(Func<GameParticipant, RoundState, List<PlayingCard>, PlayingCard> strategyA,
                                Func<GameParticipant, RoundState, List<PlayingCard>, PlayingCard> strategyB)
        {
            var shuffledDeck = CreateFullDeck().OrderBy(_ => _random.Next()).ToList();
            var trumpCard = shuffledDeck.Last();
            Console.WriteLine($"Козырь: {trumpCard}");

            var participants = InitializeParticipants();

            DistributeCards(participants, shuffledDeck);

            var currentState = new RoundState
            {
                TrumpCard = trumpCard,
                TableCards = new List<PlayingCard>()
            };

            var winningTeam = 0;
            var roundNumber = 1;

            while (participants[0].Cards.Count > 0 && participants[2].Cards.Count > 0)
            {
                var activeAttackCards = new List<PlayingCard>();

                var attackCard = strategyA(participants[0], currentState, activeAttackCards);
                currentState.TableCards.Add(attackCard);

                var defenseCard = strategyB(participants[1], currentState, activeAttackCards);

                if (CanDefend(defenseCard, attackCard, currentState.TrumpCard))
                {
                    winningTeam = 2;
                    Console.WriteLine($"Раунд {roundNumber}: {attackCard} vs {defenseCard} выиграла команда Б");
                }
                else
                {
                    winningTeam = 1;
                    Console.WriteLine($"Раунд {roundNumber}: {attackCard} vs {defenseCard} выиграла команда А");
                }

                currentState.TableCards.Clear();
                participants[0].Cards.Remove(attackCard);
                participants[1].Cards.Remove(defenseCard);
                roundNumber++;
            }

            Console.WriteLine($"Итог игры: победила {(winningTeam == 1 ? "А" : "Б")}");
            return winningTeam;
        }
    }

    internal class Program
    {
        private static readonly Random _randomStrategy = new Random();

        private static PlayingCard StrategyB(GameParticipant participant, RoundState roundState, List<PlayingCard> activeCards)
        {
            if (activeCards.Count == 0)
            {
                var availableCards = participant.Cards.ToList();
                return availableCards[_randomStrategy.Next(availableCards.Count)];
            }

            var matchingCards = participant.Cards
                .Where(card => activeCards.Any(active => active.Rank == card.Rank))
                .ToList();

            if (matchingCards.Count == 0)
            {
                return null;
            }

            return matchingCards[_randomStrategy.Next(matchingCards.Count)];
        }

        private static PlayingCard StrategyA(GameParticipant participant, RoundState roundState, List<PlayingCard> activeCards)
        {
            if (activeCards.Count == 0)
            {
                return participant.Cards.OrderByDescending(card => card.Rank).First();
            }

            return participant.Cards.FirstOrDefault(card => 
                activeCards.Any(active => active.Rank == card.Rank));
        }

        private static void Main()
        {
            const int iterations = 1000;

            var strategyAWins = 0;
            var strategyBWins = 0;
            var ties = 0;

            for (var iteration = 0; iteration < iterations; iteration++)
            {
                var simulator = new GameSimulator();
                var winningTeam = simulator.SimulateGame(StrategyA, StrategyB);

                switch (winningTeam)
                {
                    case 1:
                        strategyAWins++;
                        break;
                    case 2:
                        strategyBWins++;
                        break;
                    default:
                        ties++;
                        break;
                }
            }

            var teamAPercentage = strategyAWins / (double)iterations * 100.0;
            var teamBPercentage = strategyBWins / (double)iterations * 100.0;
            var tiesPercentage = ties / (double)iterations * 100.0;

            Console.WriteLine($"\nИтоговая статистика после {iterations} партий");
            Console.WriteLine($"Ничьих: {ties} игр, {tiesPercentage:F2}%");
            Console.WriteLine($"Команда А (1-3): {strategyAWins} побед, {teamAPercentage:F2}%");
            Console.WriteLine($"Команда Б (2-4): {strategyBWins} побед, {teamBPercentage:F2}%");
        }
    }
}
