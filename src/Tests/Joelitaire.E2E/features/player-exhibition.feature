Feature: Player Exhibition
  @timeout:150000
  Scenario: Two players race on the same deal and recover from a lost acknowledgment and disconnects
    Given two players create accounts and sign in separately
    When the host creates a Player Exhibition room and the guest joins by invite code
    And the host sets a countdown before both players mark themselves ready
    Then both players start with the same visible tableau
    When both players draw from stock
    Then both players reveal the same first stock card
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
    Then both players see a points draw

