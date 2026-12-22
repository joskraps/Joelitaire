Feature: Single Player
  Scenario: A saved Draw Three game resumes and its result appears in history
    Given a player creates an account and signs in
    When the player starts a Draw Three deal from Home
    And the player draws twice using the keyboard with focus restored after each draw
    Then three waste cards are visible
    When the player reloads the game
    Then the same waste cards and stock count are restored
    When the player concedes the deal
    Then Game History shows their Draw Three loss and final score
    And the account menu opens their stats showing one Single Player loss
  Scenario: Home and game configuration keep a consistent hierarchy on desktop and mobile
    Given a player creates an account and signs in
    Then Home presents readable mode cards and consistent actions at desktop and narrow widths
    When the player opens Single Player configuration from Home
    Then the configuration is centered and usable at desktop and narrow widths
    When the player returns Home from configuration
    Then the Home game choices are available again
    And Daily Solo standings align with the ranked run card at desktop and narrow widths
