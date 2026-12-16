package com.avgogames.codesprout.core

import com.avgogames.codesprout.core.editor.Cursor
import com.avgogames.codesprout.core.editor.EditorState
import com.avgogames.codesprout.core.editor.Slot
import com.avgogames.codesprout.core.model.Block
import com.avgogames.codesprout.core.model.BlockType
import com.avgogames.codesprout.core.model.Look
import org.junit.Assert.assertEquals
import org.junit.Assert.assertNull
import org.junit.Assert.assertTrue
import org.junit.Test

class EditorStateTest {
    @Test
    fun `adding blocks appends at the cursor`() {
        val state = EditorState().add(BlockType.MOVE).add(BlockType.TURN_LEFT)
        assertEquals(listOf(BlockType.MOVE, BlockType.TURN_LEFT), state.program.main.map { it.type })
        assertEquals(Cursor(Slot.Main, 2), state.cursor)
    }

    @Test
    fun `a new container moves the cursor inside it`() {
        val state = EditorState().add(BlockType.REPEAT).add(BlockType.MOVE)
        val repeat = state.program.main.single() as Block.Repeat
        assertEquals(1, repeat.body.size)
        assertEquals(Cursor(Slot.Body(repeat.id), 1), state.cursor)
        assertEquals(2, state.blockCount)
    }

    @Test
    fun `selecting a block puts the cursor after it`() {
        var state = EditorState().add(BlockType.MOVE).add(BlockType.MOVE)
        val first = state.program.main.first().id
        state = state.select(first).add(BlockType.TURN_RIGHT)
        assertEquals(listOf(BlockType.MOVE, BlockType.TURN_RIGHT, BlockType.MOVE), state.program.main.map { it.type })
    }

    @Test
    fun `focusing a slot puts the cursor at its end`() {
        var state = EditorState().add(BlockType.REPEAT)
        val repeatId = state.program.main.single().id
        state = state.focus(Slot.Main).add(BlockType.MOVE)
        assertEquals(listOf(BlockType.REPEAT, BlockType.MOVE), state.program.main.map { it.type })
        state = state.focus(Slot.Body(repeatId)).add(BlockType.TURN_LEFT)
        assertEquals(BlockType.TURN_LEFT, (state.program.main.first() as Block.Repeat).body.single().type)
    }

    @Test
    fun `deleting a container that holds the cursor moves the cursor to where it was`() {
        var state = EditorState().add(BlockType.MOVE).add(BlockType.REPEAT).add(BlockType.MOVE)
        val repeatId = state.program.main[1].id
        state = state.delete(repeatId)
        assertEquals(1, state.program.main.size)
        assertEquals(Cursor(Slot.Main, 1), state.cursor)
        assertNull(state.selectedId)
    }

    @Test
    fun `deleting before the cursor shifts it back`() {
        var state = EditorState().add(BlockType.MOVE).add(BlockType.TURN_LEFT)
        state = state.delete(state.program.main.first().id)
        assertEquals(Cursor(Slot.Main, 1), state.cursor)
    }

    @Test
    fun `repeat count cycles from 9 back to 2`() {
        var state = EditorState().add(BlockType.REPEAT)
        val id = state.program.main.single().id
        val seen = mutableListOf<Int>()
        repeat(8) {
            state = state.cycleTimes(id)
            seen += (state.program.main.single() as Block.Repeat).times
        }
        assertEquals(listOf(4, 5, 6, 7, 8, 9, 2, 3), seen)
    }

    @Test
    fun `if blocks cycle their look and accept else blocks`() {
        var state = EditorState().add(BlockType.IF_PATH)
        val id = state.program.main.single().id
        state = state.cycleLook(id).focus(Slot.Otherwise(id)).add(BlockType.TURN_RIGHT)
        val ifBlock = state.program.main.single() as Block.IfPath
        assertEquals(Look.LEFT, ifBlock.look)
        assertTrue(ifBlock.then.isEmpty())
        assertEquals(BlockType.TURN_RIGHT, ifBlock.otherwise.single().type)
    }

    @Test
    fun `the magic list is edited separately and root follows the cursor`() {
        var state = EditorState().focus(Slot.Magic).add(BlockType.REPEAT).add(BlockType.MOVE)
        assertEquals(Slot.Magic, state.root)
        assertTrue(state.program.main.isEmpty())
        assertEquals(2, state.program.magic.first().let { 1 + (it as Block.Repeat).body.size })
        state = state.focus(Slot.Main).add(BlockType.CALL_MAGIC)
        assertEquals(Slot.Main, state.root)
        assertEquals(3, state.blockCount)
    }

    @Test
    fun `ids stay unique after deletes`() {
        var state = EditorState().add(BlockType.MOVE).add(BlockType.MOVE)
        state = state.delete(state.program.main.first().id).add(BlockType.MOVE).add(BlockType.MOVE)
        val ids = state.program.allBlocks().map { it.id }
        assertEquals(ids.size, ids.toSet().size)
    }

    @Test
    fun `tapping a container header selects it and aims inside`() {
        var state = EditorState().add(BlockType.REPEAT).add(BlockType.MOVE).focus(Slot.Main)
        val repeatId = state.program.main.single().id
        state = state.selectInside(repeatId).add(BlockType.TURN_LEFT)
        val body = (state.program.main.single() as Block.Repeat).body
        assertEquals(listOf(BlockType.TURN_LEFT, BlockType.MOVE), body.map { it.type })
    }
}
