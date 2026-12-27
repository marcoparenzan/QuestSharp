' Behaviour of the server room. Room.Say(text) speaks to the player.

Function OnEnter(room)
    room.Say("Somewhere a fan changes pitch. The station knows you are here.")
End Function

Function OnUse(room, id)
    If id = "microwave" Then
        room.Say("You hack the microwave. Its log says: 'vault lock serviced, binder left on the top shelf'.")
    End If
End Function
