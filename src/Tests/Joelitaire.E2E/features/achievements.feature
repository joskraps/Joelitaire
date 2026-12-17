Feature: Private achievements
  Scenario: A new player opens achievements and tries today's Solo Challenge
    Given a player creates an account and signs in
    When the player opens Achievements from the account menu
    Then all badges are locked and there are no leaderboard awards
    When the player opens today's Solo Challenge and starts it
    Then the challenge goal and game are restored after a reload

  @touch
  Scenario: A player previews their awards and plays a Solo Challenge on a narrow screen
    Given a player creates an account and signs in
    When the player views the status bar with earned badges and medals on a narrow screen
    Then both types of artwork and the overflow count fit beside server latency
    When the player opens today's Solo Challenge and starts it
    Then the whole board fits in narrow portrait
    And the challenge goal and game are restored after a reload
    And the challenge goal fits beside the controls in landscape
