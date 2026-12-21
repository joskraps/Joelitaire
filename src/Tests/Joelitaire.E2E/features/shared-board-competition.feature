Feature: Shared-board competition
  Scenario: Two players compete on one board and settle a tied game
    Given a player creates an account and signs in
    When two players join a shared-board competition
    Then both players see independent scores and alternating turns
    When both competitors pass consecutively
    Then the competition is a draw in both players' histories
