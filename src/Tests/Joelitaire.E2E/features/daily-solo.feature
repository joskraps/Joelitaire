Feature: Daily Solo
  Scenario: Two players share today's deal and each gets one ranked attempt
    Given two players create accounts and sign in separately
    When both players start today's Daily Solo run
    Then both players see the same opening tableau and first stock card
    When the first player concedes their Daily Solo run
    Then their attempt is spent and the result appears in Daily Solo history

