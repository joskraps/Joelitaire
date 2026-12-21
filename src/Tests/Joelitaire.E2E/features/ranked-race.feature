Feature: Ranked Race
  @timeout:150000
  Scenario: Queued players recover from a lost acknowledgment and disconnects and settle a draw
    Given two players create accounts and sign in separately
    When both players join the ranked queue
    And only the first player accepts the ready offer
    Then the first player waits and the second player can still accept
    When the second player accepts the ready offer
    Then both players start the same ranked deal with a countdown
    When the second player draws and the acknowledgment is lost after the server commits
    And the second player retries the move
    Then the same command is acknowledged without drawing another card
    When the second player disconnects and the first player draws again
    Then the first player sees the second player reconnecting
    When the second player returns during the grace period
    Then the second player resumes the saved board and original countdown
    When the second player disconnects again and the grace period expires
    Then the returning player has conceded and the first player can still draw
    When the first player concedes with the same score
    Then both see the draw and receive exactly one ladder point
    And each player's Ranked Race history contains one draw

  Scenario: Declining a ready offer prevents an immediate rejoin
    Given two players create accounts and sign in separately
    When both players join the ranked queue
    And the second player declines the ready offer
    Then the second player has a cooldown and the first player can leave the queue
