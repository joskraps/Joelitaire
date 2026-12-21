Feature: Private two-player co-op
  Scenario: Two players share turns and settle a cooperative game
    Given a player creates an account and signs in
    When the player creates a co-op room and invites a second player
    Then both players ready up and the host starts their shared board
    When the host draws and the guest reloads the room
    Then both players see the same waste card and the guest can pass
    When both players agree to concede the co-op game
    Then both players see the loss in private co-op history
