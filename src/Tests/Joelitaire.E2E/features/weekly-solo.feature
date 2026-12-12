Feature: Weekly Solo
  Scenario: Five attempts count toward the ladder and only the best score is shown
    Given a player creates an account and signs in
    When the player concedes a Weekly Solo attempt at zero points
    And concedes a second attempt after recycling the stock
    Then the weekly ladder shows the higher score and three attempts remaining
    When the player uses their last three weekly attempts
    Then the ladder keeps the best score and prevents another run

